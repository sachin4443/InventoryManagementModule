using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace InventoryManagement.Application.Common;

/// <summary>
/// Applies a JSON body to an entity using a strict allow-list of scalar properties.
/// System/ownership columns can never be over-posted.
/// </summary>
public static class EntityPatcher
{
    public static readonly HashSet<string> ProtectedProperties = new(StringComparer.OrdinalIgnoreCase)
    {
        "Id", "OrganisationId", "CreatedAt", "CreatedBy", "UpdatedAt", "UpdatedBy", "IsDeleted", "DeletedAt", "RowVersion",
        "PasswordHash", "SecurityStamp", "NormalizedUsername", "NormalizedEmail", "TokenHash", "Token"
    };

    public static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        NumberHandling = JsonNumberHandling.AllowReadingFromString,
        Converters = { new JsonStringEnumConverter(allowIntegerValues: true) }
    };

    private static readonly NullabilityInfoContext Nullability = new();

    public static bool IsScalar(Type t)
    {
        var u = Nullable.GetUnderlyingType(t) ?? t;
        return u.IsPrimitive || u.IsEnum || u == typeof(string) || u == typeof(decimal) || u == typeof(DateTime) || u == typeof(Guid) || u == typeof(DateTimeOffset);
    }

    public static IEnumerable<PropertyInfo> WritableScalars(Type type, IEnumerable<string>? excluded = null)
    {
        var ex = new HashSet<string>(excluded ?? Array.Empty<string>(), StringComparer.OrdinalIgnoreCase);
        return type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(p => p.CanWrite && p.SetMethod!.IsPublic && IsScalar(p.PropertyType) && !ProtectedProperties.Contains(p.Name) && !ex.Contains(p.Name));
    }

    /// <summary>Copies JSON values onto <paramref name="entity"/> for every allowed property present in the body.</summary>
    public static void Apply(object entity, JsonElement body, IEnumerable<string>? excluded = null)
    {
        if (body.ValueKind != JsonValueKind.Object) throw AppException.Validation("body", "A JSON object is required.");
        var props = WritableScalars(entity.GetType(), excluded).ToDictionary(p => p.Name, StringComparer.OrdinalIgnoreCase);
        foreach (var jp in body.EnumerateObject())
        {
            if (!props.TryGetValue(jp.Name, out var prop)) continue;
            try
            {
                object? value;
                var target = prop.PropertyType;
                var underlying = Nullable.GetUnderlyingType(target);
                if (jp.Value.ValueKind == JsonValueKind.Null || (jp.Value.ValueKind == JsonValueKind.String && jp.Value.GetString() == "" && target != typeof(string)))
                {
                    if (target.IsValueType && underlying is null) continue; // cannot null a non-nullable value; ignore
                    if (!target.IsValueType && Nullability.Create(prop).WriteState == NullabilityState.NotNull)
                    {
                        if (target == typeof(string)) { prop.SetValue(entity, ""); }
                        continue; // non-nullable reference: keep a non-null value
                    }
                    value = null;
                }
                else value = jp.Value.Deserialize(target, JsonOptions);
                if (value is string s) value = s.Trim();
                prop.SetValue(entity, value);
            }
            catch (Exception ex) when (ex is JsonException or InvalidOperationException or FormatException)
            {
                throw AppException.Validation(Camel(prop.Name), $"Invalid value for {prop.Name}.");
            }
        }
    }

    public static string Camel(string s) => string.IsNullOrEmpty(s) ? s : char.ToLowerInvariant(s[0]) + s[1..];
}
