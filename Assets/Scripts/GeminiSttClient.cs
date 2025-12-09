using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

public static class GeminiSttClient
{
    // ⚠ 여기에 너가 쓰는 Gemini API 키 넣기
    private const string GeminiApiKey = "AIzaSyAfSKhUHsWsHfZQyMK05SfG3dQn_l7aRyA";

    // 오디오 이해 + 텍스트 응답용 모델
    private const string GeminiSttUrl =
        "https://generativelanguage.googleapis.com/v1beta/models/gemini-2.5-flash:generateContent";

    [Serializable]
    private class GeminiResponse
    {
        public GeminiCandidate[] candidates;
    }

    [Serializable]
    private class GeminiCandidate
    {
        public GeminiContent content;
    }

    [Serializable]
    private class GeminiContent
    {
        public GeminiPart[] parts;
    }

    [Serializable]
    private class GeminiPart
    {
        public string text;
    }

    /// <summary>
    /// AudioClip을 Gemini로 보내서 텍스트로 받아오기 (STT).
    /// onSuccess(transcript), onError(errorMessage)
    /// </summary>
    public static IEnumerator Transcribe(
        AudioClip clip,
        Action<string> onSuccess,
        Action<string> onError)
    {
        if (clip == null)
        {
            onError?.Invoke("STT: AudioClip이 없습니다.");
            yield break;
        }

        if (string.IsNullOrEmpty(GeminiApiKey))
        {
            onError?.Invoke("STT: Gemini API 키가 설정되지 않았습니다.");
            yield break;
        }

        // 1) AudioClip → WAV → Base64
        byte[] wavBytes;
        try
        {
            wavBytes = WavUtility.AudioClipToWavBytes(clip);
        }
        catch (Exception e)
        {
            onError?.Invoke("STT: WAV 변환 실패: " + e.Message);
            yield break;
        }

        string base64 = Convert.ToBase64String(wavBytes);

        // 2) 요청 JSON 만들기
        string jsonBody = BuildRequestJson(base64);
        byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonBody);

        // 3) HTTP POST
        using (UnityWebRequest req =
               new UnityWebRequest(GeminiSttUrl, "POST"))
        {
            req.uploadHandler = new UploadHandlerRaw(bodyRaw);
            req.downloadHandler = new DownloadHandlerBuffer();
            req.SetRequestHeader("Content-Type", "application/json; charset=utf-8");
            req.SetRequestHeader("x-goog-api-key", GeminiApiKey);

            yield return req.SendWebRequest();

            if (req.result != UnityWebRequest.Result.Success)
            {
                onError?.Invoke("STT: Gemini 호출 실패: " + req.error);
                Debug.LogError("[Gemini STT] Error Body: " + req.downloadHandler.text);
                yield break;
            }

            string resJson = req.downloadHandler.text;
            Debug.Log("[Gemini STT] Response JSON: " + resJson);

            GeminiResponse res = null;
            try
            {
                res = JsonUtility.FromJson<GeminiResponse>(resJson);
            }
            catch (Exception e)
            {
                onError?.Invoke("STT: 응답 파싱 실패: " + e.Message);
                yield break;
            }

            string transcript = ExtractTranscript(res);
            if (string.IsNullOrWhiteSpace(transcript))
            {
                onError?.Invoke("STT: 인식 결과가 비어 있습니다.");
                yield break;
            }

            onSuccess?.Invoke(transcript.Trim());
        }
    }

    private static string BuildRequestJson(string base64Wav)
    {
        const string prompt =
            "You are a speech-to-text model. " +
            "The user audio is Korean. " +
            "Transcribe the speech into natural Korean sentences. " +
            "Only output the transcription text, no explanations.";

        string json = $@"{{
  ""contents"": [
    {{
      ""parts"": [
        {{
          ""inlineData"": {{
            ""mimeType"": ""audio/wav"",
            ""data"": ""{base64Wav}""
          }}
        }},
        {{
          ""text"": ""{prompt}""
        }}
      ]
    }}
  ]
}}";

        return json;
    }

    private static string ExtractTranscript(GeminiResponse res)
    {
        if (res == null || res.candidates == null || res.candidates.Length == 0)
        {
            return null;
        }

        var cand = res.candidates[0];
        if (cand.content == null || cand.content.parts == null)
        {
            return null;
        }

        foreach (var p in cand.content.parts)
        {
            if (!string.IsNullOrEmpty(p.text))
            {
                return p.text;
            }
        }

        return null;
    }
}
