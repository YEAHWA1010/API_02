using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class VoiceLetterController : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] private Button recordButton;
    [SerializeField] private Button stopButton;
    [SerializeField] private Button ttsButton;

    [SerializeField] private TMP_Text statusText;      // 음성 관련 상태 메시지
    [SerializeField] private TMP_Text transcriptText;  // STT 결과 텍스트

    [Header("Audio")]
    [SerializeField] private AudioSource playbackSource; // TTS 재생용 AudioSource

    [Header("Optional")]
    [SerializeField] private TMP_Text breedText;       // 강아지 품종 텍스트 (있으면 TTS 프롬프트에 사용 가능)

    private AudioClip recordedClip;
    private bool isRecording = false;
    private string lastTranscript = null;

    // 녹음 설정
    private const int RecordSampleRate = 16000; // Gemini에서 16kHz 오디오 잘 처리함
    private const int RecordLengthSec = 2;     // 최대 2초 녹음

    private void Awake()
    {
        if (recordButton != null) recordButton.onClick.AddListener(OnClickRecord);
        if (stopButton != null) stopButton.onClick.AddListener(OnClickStop);
        if (ttsButton != null) ttsButton.onClick.AddListener(OnClickTts);

        if (stopButton != null) stopButton.interactable = false;
        if (ttsButton != null) ttsButton.interactable = false;
    }

    private void OnDestroy()
    {
        if (recordButton != null) recordButton.onClick.RemoveListener(OnClickRecord);
        if (stopButton != null) stopButton.onClick.RemoveListener(OnClickStop);
        if (ttsButton != null) ttsButton.onClick.RemoveListener(OnClickTts);
    }

    private void SetStatus(string msg)
    {
        if (statusText != null)
            statusText.text = msg;

        Debug.Log("[VoiceLetter] " + msg);
    }

    /// <summary>
    /// DogApiClient에서 품종 분석 끝났을 때 알려주고 싶으면 호출.
    /// </summary>
    public void OnDogBreedReady(string breed)
    {
        if (breedText != null)
        {
            breedText.text = "AI 추정 품종: " + breed;
        }

        SetStatus("강아지 품종 준비 완료! 영상 편지를 녹음해 보세요.");
    }

    private void OnClickRecord()
    {
        if (isRecording)
        {
            return;
        }

        if (Microphone.devices == null || Microphone.devices.Length == 0)
        {
            SetStatus("사용할 수 있는 마이크가 없습니다.");
            return;
        }

        // 이전 녹음/결과 초기화
        recordedClip = null;
        lastTranscript = null;
        if (transcriptText != null) transcriptText.text = string.Empty;

        // 마이크 녹음 시작
        recordedClip = Microphone.Start(null, false, RecordLengthSec, RecordSampleRate);
        isRecording = true;

        SetStatus("녹음 중... (최대 5초)");
        Debug.Log("Record Click");
        if (recordButton != null) recordButton.interactable = false;
        if (stopButton != null) stopButton.interactable = true;
        if (ttsButton != null) ttsButton.interactable = false;
    }

    private void OnClickStop()
    {
        if (!isRecording)
        {
            return;
        }

        // 현재 녹음 위치
        int position = Microphone.GetPosition(null);
        Microphone.End(null);
        isRecording = false;

        SetStatus("녹음 종료. 음성 인식 중...");

        if (recordButton != null) recordButton.interactable = true;
        if (stopButton != null) stopButton.interactable = false;

        if (recordedClip == null)
        {
            SetStatus("녹음된 음성이 없습니다.");
            return;
        }

        // 간단히: 전체 클립 그대로 STT에 보냄 (마지막 무음은 STT가 무시)
        StartCoroutine(RequestSttRoutine());
    }

    private IEnumerator RequestSttRoutine()
    {
        string transcript = null;
        string error = null;

        yield return StartCoroutine(
            GeminiSttClient.Transcribe(
                recordedClip,
                result => transcript = result,
                err => error = err
            )
        );

        if (!string.IsNullOrEmpty(error))
        {
            SetStatus(error);
            yield break;
        }

        lastTranscript = transcript;

        if (transcriptText != null)
            transcriptText.text = transcript;

        SetStatus("음성 인식 완료!");

        if (ttsButton != null) ttsButton.interactable = !string.IsNullOrWhiteSpace(lastTranscript);
    }

    private void OnClickTts()
    {
        if (string.IsNullOrWhiteSpace(lastTranscript))
        {
            SetStatus("먼저 음성을 녹음해서 문장을 만들어야 합니다.");
            return;
        }

        StartCoroutine(PlayTtsRoutine());
    }

    private IEnumerator PlayTtsRoutine()
    {
        SetStatus("TTS 생성 중...");

        AudioClip ttsClip = null;
        string error = null;

        // 품종 정보가 있으면 살짝 컨텍스트 넣어줄 수도 있음 (선택사항)
        string prefix = "";
        if (breedText != null && !string.IsNullOrWhiteSpace(breedText.text))
        {
            prefix = ""; // 굳이 프롬프트에 안 넣어도 되지만, 넣고 싶으면 여기에 문장 추가
        }

        string textToSpeak = prefix + lastTranscript;

        yield return StartCoroutine(
            GeminiTtsClient.Synthesize(
                textToSpeak,
                clip => ttsClip = clip,
                err => error = err
            )
        );

        if (!string.IsNullOrEmpty(error))
        {
            SetStatus(error);
            yield break;
        }

        if (ttsClip != null && playbackSource != null)
        {
            playbackSource.Stop();
            playbackSource.clip = ttsClip;
            playbackSource.Play();
            SetStatus("강아지에게 영상 편지 재생 중...");
        }
        else
        {
            if (ttsClip == null)
                SetStatus("TTS 오디오 재생에 실패했습니다. (ttsClip이 null)");
            else if (playbackSource == null)
                SetStatus("TTS 오디오 재생에 실패했습니다. (playbackSource가 할당되지 않음)");
            else
                SetStatus("TTS 오디오 재생에 실패했습니다.");
        }
    }

    
}
