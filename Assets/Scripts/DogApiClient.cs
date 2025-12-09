using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class DogApiClient : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private RawImage dogImage;     // 강아지 이미지 표시용
    [SerializeField] private Button getDogButton;   // "Get Dog" 버튼
    [SerializeField] private TMP_Text statusText;   // 상태 메시지 표시
    [SerializeField] private TMP_Text breedText;    // AI가 추정한 품종 표시용

    private bool _isRequesting = false;

    private void Awake()
    {
        if (getDogButton != null)
        {
            getDogButton.onClick.AddListener(OnClickGetDog);
        }
    }

    private void OnDestroy()
    {
        if (getDogButton != null)
        {
            getDogButton.onClick.RemoveListener(OnClickGetDog);
        }
    }

    private void OnClickGetDog()
    {
        if (_isRequesting)
        {
            return;
        }

        StartCoroutine(GetDogAndAnalyzeRoutine());
    }

    private void SetStatus(string msg)
    {
        if (statusText != null)
            statusText.text = msg;

        Debug.Log("[DogAPI] " + msg);
    }

    private IEnumerator GetDogAndAnalyzeRoutine()
    {
        _isRequesting = true;

        if (breedText != null)
            breedText.text = string.Empty;

        SetStatus("강아지 찾는 중...");

        // 1) 강아지 이미지 가져오기
        Texture2D dogTex = null;
        string dogUrl = null;
        string error = null;

        yield return StartCoroutine(
            DogApiService.FetchRandomDogTexture(
                (tex, url) =>
                {
                    dogTex = tex;
                    dogUrl = url;
                },
                err =>
                {
                    error = err;
                }
            )
        );

        if (!string.IsNullOrEmpty(error))
        {
            SetStatus(error);
            _isRequesting = false;
            yield break;
        }

        // 2) UI에 이미지 표시
        if (dogImage != null && dogTex != null)
        {
            dogImage.texture = dogTex;
        }

        // 3) 파일로 저장
        string savedPath = ImageSaver.SaveTextureToPng(dogTex);
        Debug.Log("[DogAPI] Saved image: " + savedPath);

        // 4) Gemini에게 품종 분석 요청
        SetStatus("AI에게 강아지 품종 물어보는 중...");

        string breed = null;
        error = null;

        yield return StartCoroutine(
            GeminiVisionClient.AnalyzeDogBreed(
                dogTex,
                result =>
                {
                    breed = result;
                },
                err =>
                {
                    error = err;
                }
            )
        );

        if (!string.IsNullOrEmpty(error))
        {
            SetStatus(error);
            _isRequesting = false;
            yield break;
        }

        if (breedText != null)
        {
            breedText.text = "AI 추정 품종: " + breed;
        }

        SetStatus("완료! 또 눌러봐요.");
        _isRequesting = false;
    }
}
