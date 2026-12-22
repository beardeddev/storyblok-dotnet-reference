using System.Text.Json;
using BlokForge.Storyblok.Serialization;
using BlokForge.Storyblok.Models;

namespace BlokForge.Storyblok;

/// <summary>
/// Configuration options for the Storyblok Content Delivery API client.
/// </summary>
/// <remarks>
/// See <see href="https://www.storyblok.com/docs/api/content-delivery/v2">
/// Content Delivery API</see> for authentication and regional endpoints.
/// </remarks>
public sealed class StoryblokOptions
{
    private readonly object _serializerLock = new();
    private JsonSerializerOptions? _serializerOptions;
    
    /// <summary>
    /// Base URL of the Storyblok Content Delivery API v2.
    /// Defaults to the European Union endpoint.
    /// </summary>
    public string BaseUrl { get; set; } = "https://api.storyblok.com/v2/cdn/";

    /// <summary>
    /// Public or preview Content Delivery API access token.
    /// A preview token is required to retrieve draft content.
    /// </summary>
    public string AccessToken { get; set; } = string.Empty;

    /// <summary>
    /// Maximum duration of an HTTP request.
    /// </summary>
    public TimeSpan Timeout { get; set; } = TimeSpan.FromSeconds(30);
    
    private readonly Dictionary<string, Type> _components = new(StringComparer.Ordinal);

    /// <summary>
    /// Maps Storyblok component technical names to their
    /// corresponding CLR content types.
    /// </summary>
    public IReadOnlyDictionary<string, Type> Components => _components;

    /// <summary>
    /// Registers a CLR type for a Storyblok component.
    /// </summary>
    /// <typeparam name="T">The concrete component type.</typeparam>
    /// <param name="name">
    /// The technical name of the component in Storyblok.
    /// </param>
    /// <exception cref="InvalidOperationException">
    /// A different CLR type is already registered for the component.
    /// </exception>
    public void RegisterComponent<T>(string name) where T : Component
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        var type = typeof(T);

        if (type.IsAbstract)
        {
            throw new ArgumentException($"Component type '{type.Name}' must be concrete.");
        }

        lock (_serializerLock)
        {
            if (_components.TryGetValue(name, out var existingType))
            {
                if (existingType != type)
                {
                    throw new InvalidOperationException(
                        $"Component '{name}' is already registered with type '{existingType.Name}'.");
                }

                return;
            }

            _components[name] = type;
            _serializerOptions = null;
        }
    }
    
    /// <summary>
    /// Returns the serializer options associated with the current
    /// Storyblok component configuration.
    /// </summary>
    internal JsonSerializerOptions GetSerializerOptions()
    {
        lock (_serializerLock)
        {
            if (_serializerOptions is not null)
            {
                return _serializerOptions;
            }

            var options = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true,
                AllowDuplicateProperties = false
            };

            options.Converters.Add(new StoryblokDateTimeConverter());
            options.Converters.Add(new NullableStoryblokDateTimeConverter());
            options.Converters.Add(new ComponentJsonConverter(_components));

            _serializerOptions = options;

            return _serializerOptions;
        }
    }
}
