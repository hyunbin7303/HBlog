using System.Text.Json.Serialization;

namespace HBlog.Domain.Entities;

[JsonConverter(typeof(JsonStringEnumConverter<EntryType>))]
public enum EntryType { Post = 1, Gallery = 2 }

[JsonConverter(typeof(JsonStringEnumConverter<EntryStatus>))]
public enum EntryStatus { Draft = 1, Published = 2 }
