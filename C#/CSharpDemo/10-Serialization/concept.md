# 10.1 ToJsonDemo.cs
Purpose:
	This file converts an `ArticleExport` object into JSON, saves it in json file, reads it back, and rebuilds an `ArticleExport` object.
Flow:
	ArticleExport object
    → Serialize JSON string
    → File.WriteAllText

	.json file
    → File.ReadAllText JSON string
	→ Deserialize new ArticleExport object

# 10.2 ToXmlDemo.cs
Purpose:
	This file converts an `ArticleExport` object into XML, saves it in xml file, reads it back, and rebuilds an `ArticleExport` object.

































		NewtonsoftJsonDemo.cs						ToJsonDemo.cs
Library	Newtonsoft.Json, an additional package		System.Text.Json, included with modern .NET
Serialize	JsonConvert.SerializeObject(...)		JsonSerializer.Serialize(...)
Deserialize	JsonConvert.DeserializeObject<T>(...)	JsonSerializer.Deserialize<T>(...)
Configuration	JsonSerializerSettings				JsonSerializerOptions
JSON property names	[JsonProperty("articleId")]		PropertyNamingPolicy = JsonNamingPolicy.CamelCase
on model properties	
Enum values	StringEnumConverter writes names		JsonStringEnumConverter does the same
such as "Published"	
Formatting	Formatting.Indented						WriteIndented = true

