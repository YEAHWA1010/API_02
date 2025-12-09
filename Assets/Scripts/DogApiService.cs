using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

public static class DogApiService
{
    private const string DogApiUrl = "https://dog.ceo/api/breeds/image/random";

    [Serializable]
    private class DogApiResponse
    {
        public string message; // 이미지 URL
        public string status;  // "success" or "error"
    }

    /// <summary>
    /// dog.ceo에서 랜덤 강아지 이미지 URL을 가져오고, 이미지를 Texture2D로 다운로드하는 코루틴
    /// onSuccess(Texture2D, imageUrl), onError(errorMessage)
    /// </summary>
    public static IEnumerator FetchRandomDogTexture(
        Action<Texture2D, string> onSuccess,
        Action<string> onError)
    {
        // 1) JSON 요청: 랜덤 이미지 URL 가져오기
        using (UnityWebRequest request = UnityWebRequest.Get(DogApiUrl))
        {
            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                onError?.Invoke("강아지 API 요청 실패: " + request.error);
                yield break;
            }

            string json = request.downloadHandler.text;
            DogApiResponse res = null;

            try
            {
                res = JsonUtility.FromJson<DogApiResponse>(json);
            }
            catch (Exception e)
            {
                onError?.Invoke("강아지 API JSON 파싱 실패: " + e.Message);
                yield break;
            }

            if (res == null || res.status != "success" || string.IsNullOrEmpty(res.message))
            {
                onError?.Invoke("강아지 API 응답이 이상합니다.");
                yield break;
            }

            string imageUrl = res.message;

            // 2) 이미지 다운로드
            using (UnityWebRequest texReq = UnityWebRequestTexture.GetTexture(imageUrl))
            {
                yield return texReq.SendWebRequest();

                if (texReq.result != UnityWebRequest.Result.Success)
                {
                    onError?.Invoke("이미지 다운로드 실패: " + texReq.error);
                    yield break;
                }

                Texture2D tex = DownloadHandlerTexture.GetContent(texReq);
                onSuccess?.Invoke(tex, imageUrl);
            }
        }
    }
}
