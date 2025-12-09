using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

public static class GeminiTtsClient
{
    // ⚠ 여기도 같은 Gemini API 키 사용
    private const string GeminiApiKey = "AIzaSyAfSKhUHsWsHfZQyMK05SfG3dQn_l7aRyA";

    // TTS 전용 모델 엔드포인트 (문서 기준)
    private const string GeminiTtsUrl =
        "https://generativelanguage.googleapis.com/v1beta/models/gemini-2.5-flash-preview-tts:generateContent";

    // TTS 응답 구조
    [Serializable]
    private class GeminiTtsResponse
    {
        public TtsCandidate[] candidates;
    }

    [Serializable]
    private class TtsCandidate
    {
        public TtsContent content;
    }

    [Serializable]
    private class TtsContent
    {
        public TtsPart[] parts;
    }

    [Serializable]
    private class TtsPart
    {
        public TtsInlineData inlineData;
    }

    [Serializable]
    private class TtsInlineData
    {
        public string mimeType;
        public string data;   // base64 PCM 데이터
    }

    /// <summary>
    /// text를 읽어주는 TTS AudioClip 생성.
    /// onSuccess(AudioClip), onError(errorMessage)
    /// </summary>
    public static IEnumerator Synthesize(
        string text,
        Action<AudioClip> onSuccess,
        Action<string> onError)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            onError?.Invoke("TTS: 변환할 텍스트가 없습니다.");
            yield break;
        }

        if (string.IsNullOrEmpty(GeminiApiKey))
        {
            onError?.Invoke("TTS: Gemini API 키가 설정되지 않았습니다.");
            yield break;
        }

        // 1) 요청 JSON 만들기
        string jsonBody = BuildRequestJson(text);
        byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonBody);

        // 2) HTTP POST
        using (UnityWebRequest req =
               new UnityWebRequest(GeminiTtsUrl, "POST"))
        {
            req.uploadHandler = new UploadHandlerRaw(bodyRaw);
            req.downloadHandler = new DownloadHandlerBuffer();
            req.SetRequestHeader("Content-Type", "application/json; charset=utf-8");
            req.SetRequestHeader("x-goog-api-key", GeminiApiKey);

            yield return req.SendWebRequest();

            if (req.result != UnityWebRequest.Result.Success)
            {
                onError?.Invoke("TTS: Gemini 호출 실패: " + req.error);
                Debug.LogError("[Gemini TTS] Error Body: " + req.downloadHandler.text);
                yield break;
            }

            string resJson = req.downloadHandler.text;
            Debug.Log("[Gemini TTS] Response JSON: " + resJson);

            GeminiTtsResponse res = null;
            try
            {
                res = JsonUtility.FromJson<GeminiTtsResponse>(resJson);
            }
            catch (Exception e)
            {
                onError?.Invoke("TTS: 응답 파싱 실패: " + e.Message);
                yield break;
            }

            string base64Pcm = ExtractPcmBase64(res);
            if (string.IsNullOrEmpty(base64Pcm))
            {
                onError?.Invoke("TTS: 오디오 데이터가 없습니다.");
                yield break;
            }

            byte[] pcmBytes;
            try
            {
                pcmBytes = Convert.FromBase64String(base64Pcm);
            }
            catch (Exception e)
            {
                onError?.Invoke("TTS: Base64 디코딩 실패: " + e.Message);
                yield break;
            }

            // 문서 기준: 24kHz, mono, 16-bit PCM
            const int sampleRate = 24000;
            const int channels = 1;
            const int bytesPerSample = 2;

            int sampleCount = pcmBytes.Length / bytesPerSample;
            float[] samples = new float[sampleCount];

            for (int i = 0; i < sampleCount; ++i)
            {
                short sample = (short)(pcmBytes[i * 2] | (pcmBytes[i * 2 + 1] << 8));
                samples[i] = sample / 32768f;
            }

            AudioClip clip = AudioClip.Create(
                "GeminiTTS",
                sampleCount,
                channels,
                sampleRate,
                false
            );
            clip.SetData(samples, 0);

            onSuccess?.Invoke(clip);
        }
    }

    private static string BuildRequestJson(string text)
    {
        // JSON 안에서 깨지지 않도록 간단 이스케이프
        string escaped = EscapeJson(text);

        // voiceName은 문서에서 제공하는 프리셋 중 하나 (예: Kore)
        string json = $@"{{
  ""contents"": [{{
    ""parts"": [{{
      ""text"": ""{escaped}""
    }}]
  }}],
  ""generationConfig"": {{
    ""responseModalities"": [""AUDIO""],
    ""speechConfig"": {{
      ""voiceConfig"": {{
        ""prebuiltVoiceConfig"": {{
          ""voiceName"": ""Kore""
        }}
      }}
    }}
  }},
  ""model"": ""gemini-2.5-flash-preview-tts""
}}";

        return json;
    }

    private static string EscapeJson(string s)
    {
        if (string.IsNullOrEmpty(s))
        {
            return "";
        }

        return s
            .Replace("\\", "\\\\")
            .Replace("\"", "\\\"")
            .Replace("\n", "\\n")
            .Replace("\r", "\\r")
            .Replace("\t", "\\t");
    }

    private static string ExtractPcmBase64(GeminiTtsResponse res)
    {
        if (res == null || res.candidates == null || res.candidates.Length == 0)
        {
            return null;
        }

        var cand = res.candidates[0];
        if (cand.content == null || cand.content.parts == null || cand.content.parts.Length == 0)
        {
            return null;
        }

        var part = cand.content.parts[0];
        if (part.inlineData == null || string.IsNullOrEmpty(part.inlineData.data))
        {
            return null;
        }

        return part.inlineData.data;
    }
}
