using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

public static class GeminiVisionClient
{
    // ⚠ 여기 네 키 넣기 (깃허브 등 외부에 올리면 안 됨)
    private const string GeminiApiKey = "AIzaSyAfSKhUHsWsHfZQyMK05SfG3dQn_l7aRyA";

    // v1beta + gemini-1.5-flash 조합 사용
    private const string GeminiUrl =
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

    public static IEnumerator AnalyzeDogBreed(
        Texture2D tex,
        Action<string> onSuccess,
        Action<string> onError)
    {
        if (tex == null)
        {
            onError?.Invoke("분석할 이미지가 없습니다.");
            yield break;
        }

        if (string.IsNullOrEmpty(GeminiApiKey))
        {
            onError?.Invoke("Gemini API 키가 설정되지 않았습니다.");
            yield break;
        }

        // 1) Texture → JPG → Base64
        byte[] jpgBytes = tex.EncodeToJPG();
        string base64 = Convert.ToBase64String(jpgBytes);

        // 2) 요청 JSON 문자열 직접 생성
        string jsonBody = BuildRequestJson(base64);
        byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonBody);

        // 3) HTTP POST 호출
        using (UnityWebRequest req =
               new UnityWebRequest(GeminiUrl, "POST"))
        {
            req.uploadHandler = new UploadHandlerRaw(bodyRaw);
            req.downloadHandler = new DownloadHandlerBuffer();
            req.SetRequestHeader("Content-Type", "application/json; charset=utf-8");
            req.SetRequestHeader("x-goog-api-key", GeminiApiKey);  // 헤더 방식

            yield return req.SendWebRequest();

            if (req.result != UnityWebRequest.Result.Success)
            {
                onError?.Invoke("Gemini 호출 실패: " + req.error);
                Debug.LogError("[Gemini] Error Body: " + req.downloadHandler.text);
                yield break;
            }

            string resJson = req.downloadHandler.text;
            Debug.Log("[Gemini] Response JSON: " + resJson);

            GeminiResponse res = null;
            try
            {
                res = JsonUtility.FromJson<GeminiResponse>(resJson);
            }
            catch (Exception e)
            {
                onError?.Invoke("Gemini 응답 파싱 실패: " + e.Message);
                yield break;
            }

            string breed = ExtractBreed(res);
            if (string.IsNullOrWhiteSpace(breed))
                breed = "Unknown";

            onSuccess?.Invoke(breed.Trim());
        }
    }

    private static string BuildRequestJson(string base64Image)
    {
        const string prompt =
            "You are a dog breed classifier. Look at the image and answer with only the dog's breed name in English, " +
            "like 'Shiba Inu' or 'Golden Retriever'. If you are not sure or the image is not a dog, answer exactly 'Unknown'.";

        string json = $@"{{
  ""contents"": [
    {{
      ""parts"": [
        {{
          ""inlineData"": {{
            ""mimeType"": ""image/jpeg"",
            ""data"": ""{base64Image}""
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

    private static string ExtractBreed(GeminiResponse res)
    {
        if (res == null || res.candidates == null || res.candidates.Length == 0)
        {
            return null;
        }

        GeminiCandidate cand = res.candidates[0];
        if (cand.content == null || cand.content.parts == null || cand.content.parts.Length == 0)
        {
            return null;
        }

        foreach (var part in cand.content.parts)
        {
            if (!string.IsNullOrEmpty(part.text))
            {
                return part.text;
            }
        }

        return null;
    }
}
