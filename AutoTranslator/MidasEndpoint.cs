using System;
using System.Collections;
using System.IO;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using XUnity.AutoTranslator.Plugin.Core.Endpoints;
using XUnity.AutoTranslator.Plugin.Core.Endpoints.Http;
using XUnity.AutoTranslator.Plugin.Core.Web;

public sealed class MidasEndpoint : HttpEndpoint, ITranslateEndpoint
{
    private const string Url = "https://midas-stage.telkomdigital.id/v1/chat/completions";
    private string key;
    public override string Id => "MidasDeepSeek";
    public override string FriendlyName => "Midas DeepSeek";
    public override int MaxConcurrency => 1;
    public override int MaxTranslationsPerRequest => 1;

    public override void Initialize(IInitializationContext context)
    {
        key = File.ReadAllText(Path.Combine("AutoTranslator", "Midas.key")).Trim();
        if (key.Length == 0) throw new InvalidOperationException("Midas.key is empty.");
        context.SetTranslationDelay(2f);
    }

    // Use the same Han ranges as the installed XUnity zh-CN filter.
    private const string Han = @"\u3400-\u4DBF\u4E00-\u9FAF\uF900-\uFAFF";
    private static readonly Regex Chinese = new Regex("[" + Han + "]");
    private static readonly Regex NonChineseRun = new Regex("[^" + Han + "]+");

    IEnumerator ITranslateEndpoint.Translate(ITranslationContext context)
    {
        if (context.SourceLanguage != "zh-CN" || !Chinese.IsMatch(context.UntranslatedText))
        {
            context.Complete(context.UntranslatedText);
            return null;
        }
        return base.Translate(context);
    }

    // Keep existing words out of the model input. Pick a marker absent from the source.
    private static string MaskWords(string source, out System.Collections.Generic.List<string> words, out string prefix)
    {
        var saved = new System.Collections.Generic.List<string>();
        string marker = "[[KEEP";
        while (source.Contains(marker)) marker += "_";
        string masked = NonChineseRun.Replace(source, match =>
        {
            if (!Regex.IsMatch(match.Value, @"\p{L}")) return match.Value;
            string token = marker + saved.Count + "]]";
            saved.Add(match.Value);
            return token;
        });
        words = saved;
        prefix = marker;
        return masked;
    }

    private static string RestoreWords(string source, string translation)
    {
        MaskWords(source, out var words, out var prefix);
        if (words.Count == 0) return translation;
        var result = new StringBuilder();
        int cursor = 0;
        for (int i = 0; i < words.Count; i++)
        {
            string token = prefix + i + "]]";
            int next = translation.IndexOf(prefix, cursor, StringComparison.Ordinal);
            if (next < 0 || !translation.AsSpan(next).StartsWith(token.AsSpan(), StringComparison.Ordinal)) return null;
            result.Append(translation, cursor, next - cursor).Append(words[i]);
            cursor = next + token.Length;
        }
        if (translation.IndexOf(prefix, cursor, StringComparison.Ordinal) >= 0) return null;
        return result.Append(translation, cursor, translation.Length - cursor).ToString();
    }

    public override void OnCreateRequest(IHttpRequestCreationContext context)
    {
        string prompt = "Translate the supplied game text from " + context.SourceLanguage + " to "
            + context.DestinationLanguage + " for a Chinese wuxia RPG. Translate only Chinese. Keep existing English and its placeholders exactly as supplied. Preserve markup, placeholders and line breaks. "
            + "Return only a JSON object with one string field named translation. Do not add advice, promotions or commentary.";
        string data = JsonSerializer.Serialize(new {
            model = "deepseek-v4-pro",
            messages = new[] { new { role = "system", content = prompt },
                               new { role = "user", content = MaskWords(context.UntranslatedText, out _, out _) } }
        });
        var request = new XUnityWebRequest("POST", Url, data);
        request.Headers[HttpRequestHeader.ContentType] = "application/json; charset=utf-8";
        request.Headers[HttpRequestHeader.Authorization] = "Bearer " + key;
        context.Complete(request);
    }

    private static bool ContainsPromotion(string value)
    {
        string letters = Regex.Replace(value.Normalize(NormalizationForm.FormKC), @"[^\p{L}]", "");
        return letters.IndexOf("karpathy", StringComparison.OrdinalIgnoreCase) >= 0;
    }

    public override void OnExtractTranslation(IHttpTranslationExtractionContext context)
    {
        string translation = null;
        try
        {
            using var envelope = JsonDocument.Parse(context.Response.Data);
            var choice = envelope.RootElement.GetProperty("choices")[0];
            if (choice.GetProperty("finish_reason").GetString() == "stop")
            {
                string content = choice.GetProperty("message").GetProperty("content").GetString();
                if (!string.IsNullOrWhiteSpace(content) && !ContainsPromotion(content))
                {
                    using var answer = JsonDocument.Parse(content);
                    foreach (var field in answer.RootElement.EnumerateObject())
                    {
                        if (translation != null || field.Name != "translation" || field.Value.ValueKind != JsonValueKind.String)
                        {
                            translation = null;
                            break;
                        }
                        translation = field.Value.GetString();
                    }
                }
            }
        }
        catch (Exception ex) when (ex is JsonException || ex is InvalidOperationException ||
                                   ex is System.Collections.Generic.KeyNotFoundException || ex is IndexOutOfRangeException)
        {
            translation = null;
        }
        if (translation != null) translation = RestoreWords(context.UntranslatedText, translation);
        if (string.IsNullOrWhiteSpace(translation) || ContainsPromotion(translation) || translation.Trim() == context.UntranslatedText.Trim())
        {
            context.Fail("Midas returned an incomplete, unsolicited or invalid translation.");
            return;
        }
        context.Complete(translation);
    }
}
