// staged bootstrapping / hierarchical service container
//   for plugin architectures, CLI tools, and apps where runtime state or configuration dictates what modules should be loaded

// enforces strict layering via AddServices calls so core infrastructure can't accidentally couple itself to downstream feature modules
// services added in later calls won't be injected into services added in early calls

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using System.Reflection;
using System.Runtime.Loader;

public sealed class ServiceHost : IServiceProvider, IServiceScopeFactory, IDisposable
{
  private readonly List<ServiceProvider> _providers = new();
  private readonly HashSet<Type> _knownClosedTypes = new();
  private readonly List<ServiceDescriptor> _openGenericDescriptors = new();

  public void AddServices(Action<IServiceCollection> configure)
  {
    var services = new ServiceCollection();

    // Register a scoped holder that points to the previous stage's active scope
    services.AddScoped<ParentScopeAccessor>();

    // Forward closed types from previous stages
    if (_providers.Count > 0)
    {
      var previousProvider = _providers[^1];
      foreach (var serviceType in _knownClosedTypes)
      {
        services.AddTransient(serviceType, sp =>
        {
          // Use the linked parent scope if we're inside a scope; otherwise fall back to root
          var parentProvider = sp.GetRequiredService<ParentScopeAccessor>().ParentProvider
                                       ?? previousProvider;
          return parentProvider.GetRequiredService(serviceType);
        });
      }

      // Carry forward open generics (e.g., ILogger<T>, IOptions<T>)
      foreach (var openGeneric in _openGenericDescriptors)
      {
        services.Add(openGeneric);
      }
    }

    // Register the new batch
    var batch = new ServiceCollection();
    configure(batch);

    foreach (var descriptor in batch)
    {
      services.Add(descriptor);

      if (descriptor.ServiceType.IsGenericTypeDefinition)
      {
        _openGenericDescriptors.Add(descriptor);
      }
      else
      {
        _knownClosedTypes.Add(descriptor.ServiceType);
      }
    }

    // Ensure services injecting IServiceScopeFactory get linked scopes up to this stage
    var stageDepth = _providers.Count + 1;
    services.AddSingleton<IServiceScopeFactory>(new LayeredScopeFactory(_providers, stageDepth));

    _providers.Add(services.BuildServiceProvider());
  }

  public object? GetService(Type serviceType) =>
      _providers.Count > 0 ? _providers[^1].GetService(serviceType) : null;

  public IServiceScope CreateScope() =>
      new LayeredScope(_providers, _providers.Count);

  public void Dispose()
  {
    for (int i = _providers.Count - 1; i >= 0; i--)
    {
      _providers[i].Dispose();
    }
    _providers.Clear();
  }

  private sealed class ParentScopeAccessor
  {
    public IServiceProvider? ParentProvider { get; set; }
  }

  private sealed class LayeredScopeFactory(List<ServiceProvider> providers, int depth) : IServiceScopeFactory
  {
    public IServiceScope CreateScope() => new LayeredScope(providers, depth);
  }

  private sealed class LayeredScope : IServiceScope
  {
    private readonly List<IServiceScope> _scopes = new();

    public IServiceProvider ServiceProvider => _scopes[^1].ServiceProvider;

    public LayeredScope(List<ServiceProvider> providers, int depth)
    {
      for (int i = 0; i < depth; i++)
      {
        var scope = providers[i].CreateScope();

        // Link this stage's scope to the previous stage's scope
        if (i > 0)
        {
          var accessor = scope.ServiceProvider.GetRequiredService<ParentScopeAccessor>();
          accessor.ParentProvider = _scopes[i - 1].ServiceProvider;
        }

        _scopes.Add(scope);
      }
    }

    public void Dispose()
    {
      // Dispose scopes in reverse order (LIFO)
      for (int i = _scopes.Count - 1; i >= 0; i--)
      {
        _scopes[i].Dispose();
      }
    }
  }
}


[AttributeUsage(AttributeTargets.Class, AllowMultiple = true, Inherited = false)]
public abstract class RegisterServiceAttribute() : Attribute
{
  public virtual ServiceLifetime RegisterServiceLifetime() => ServiceLifetime.Transient;
  public virtual Type RegisterServiceType(Type reflectedType) => reflectedType;
}

public interface IServiceCollector
{
  internal IServiceCollector AddRule(Action<Type, Action<ServiceDescriptor>> rule);
}

internal sealed class ServiceCollector : IServiceCollector
{
  private readonly List<Action<Type, Action<ServiceDescriptor>>> _rules = new();

  IServiceCollector IServiceCollector.AddRule(Action<Type, Action<ServiceDescriptor>> rule)
  {
    _rules.Add(rule);
    return this;
  }

  internal void Apply(Type type, IServiceCollection services)
  {
    // Track (ServiceType, ImplementationType) per scanned class
    var seen = new HashSet<(Type ServiceType, Type? ImplementationType)>();

    void Register(ServiceDescriptor descriptor)
    {
      if (seen.Add((descriptor.ServiceType, descriptor.ImplementationType)))
      {
        services.Add(descriptor);
      }
    }

    foreach (var rule in _rules)
    {
      rule(type, Register);
    }
  }
}

public static class ServiceCollectionReflectionExtensions
{
  public static IServiceCollection AddServicesFromAssembly(
      this IServiceCollection services,
      Assembly assembly,
      Action<IServiceCollector> collect)
  {
    var collector = new ServiceCollector();
    collect(collector);

    Type[] types;
    try
    {
      types = assembly.GetExportedTypes();
    }
    catch (ReflectionTypeLoadException ex)
    {
      types = ex.Types.Where(t => t is not null && t.IsPublic).ToArray()!;
    }

    foreach (var type in types)
    {
      if (!type.IsClass || type.IsAbstract)
        continue;

      collector.Apply(type, services);
    }

    return services;
  }

  public static IServiceCollector OfType<T>(
      this IServiceCollector collector,
      ServiceLifetime defaultLifetime = ServiceLifetime.Transient)
      => collector.OfType(typeof(T), defaultLifetime);

  public static IServiceCollector OfType(
      this IServiceCollector collector,
      Type serviceType,
      ServiceLifetime defaultLifetime = ServiceLifetime.Transient)
  {
    return collector.AddRule((implementationType, register) =>
    {
      if (serviceType != implementationType && serviceType.IsAssignableFrom(implementationType))
      {
        register(new ServiceDescriptor(serviceType, implementationType, defaultLifetime));
      }
    });
  }

  public static IServiceCollector WithAttribute(this IServiceCollector collector, Type attributeType)
  {
    if (!typeof(RegisterServiceAttribute).IsAssignableFrom(attributeType))
      throw new ArgumentException($"{attributeType.Name} must inherit from {nameof(RegisterServiceAttribute)}.", nameof(attributeType));

    return collector.AddRule((implementationType, register) =>
    {
      var attributes = implementationType.GetCustomAttributes(attributeType, inherit: false).OfType<RegisterServiceAttribute>();
      foreach (var attr in attributes)
      {
        var serviceType = attr.RegisterServiceType(implementationType);
        if (!implementationType.IsAssignableTo(serviceType))
          throw new ArgumentException($"{implementationType.Name} must inherit from {serviceType.Name}.");
        var lifetime = attr.RegisterServiceLifetime();
        register(new ServiceDescriptor(serviceType, implementationType, lifetime));
      }
    });
  }

  public static IServiceCollector WithAttribute<T>(this IServiceCollector collector)
      where T : RegisterServiceAttribute
      => collector.WithAttribute(typeof(T));
}

public sealed class PluginLoadContext(string pluginPath) : AssemblyLoadContext(isCollectible: false)
{
  private readonly AssemblyDependencyResolver _resolver = new(pluginPath);

  protected override Assembly? Load(AssemblyName assemblyName)
  {
    // Let shared contracts (attributes, interfaces) resolve from the host's Default context
    string? assemblyPath = _resolver.ResolveAssemblyToPath(assemblyName);
    return assemblyPath is not null ? LoadFromAssemblyPath(assemblyPath) : null;
  }
}
