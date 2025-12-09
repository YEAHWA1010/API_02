using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class DogGuessGameManager : MonoBehaviour
{
    // ====== 1. 상태 정의 ======
    private enum GameState
    {
        Intro,              // 인트로 화면
        Ready,              // 게임 패널만 열려 있고, 강아지 생성 대기
        LoadingDog,         // 강아지/AI 호출 중
        WaitingPlayerGuess, // 플레이어 입력 대기
        ShowingResult,      // 정답/오답 표시
        VoiceLetter         // 영상 편지 화면
    }

    private GameState _state = GameState.Intro;

    // ====== 2. UI 참조 ======
    [Header("Panels")]
    [SerializeField] private GameObject introPanel;
    [SerializeField] private GameObject gamePanel;
    [SerializeField] private GameObject voiceLetterPanel;

    [Header("Intro UI")]
    [SerializeField] private Button startGameButton;

    [Header("Game UI")]
    [SerializeField] private RawImage dogImage;              // 강아지 이미지 표시용
    [SerializeField] private AspectRatioFitter dogImageFitter; // ★ 비율 맞추기용
    [SerializeField] private TMP_Text statusText;            // 상태 메시지
    [SerializeField] private TMP_InputField guessInput;      // 플레이어 입력
    [SerializeField] private Button submitGuessButton;       // 정답 제출
    [SerializeField] private TMP_Text answerText;            // 결과 출력
    [SerializeField] private Button playAgainButton;         // 다시하기
    [SerializeField] private Button goToVoiceLetterButton;   // 영상 편지로

    [Header("Game UI - Controls")]
    [SerializeField] private Button fetchDogButton;          // 랜덤 강아지 생성 버튼

    [Header("Voice Letter")]
    [SerializeField] private VoiceLetterController voiceLetterController;

    // ====== 3. 내부 상태 ======
    private bool _isBusy = false;            // 네트워크 등 작업 중일 때 버튼 연타 막기
    private Texture2D _currentDogTex = null; // 현재 강아지 텍스처
    private string _currentAiBreed = null;   // Gemini가 판단한 품종

    private void Awake()
    {
        // 버튼 이벤트 연결
        if (startGameButton != null)
            startGameButton.onClick.AddListener(OnClickStartGame);

        if (fetchDogButton != null)
            fetchDogButton.onClick.AddListener(OnClickFetchDog);

        if (submitGuessButton != null)
            submitGuessButton.onClick.AddListener(OnClickSubmitGuess);

        if (playAgainButton != null)
            playAgainButton.onClick.AddListener(OnClickPlayAgain);

        if (goToVoiceLetterButton != null)
            goToVoiceLetterButton.onClick.AddListener(OnClickGoToVoiceLetter);

        // 초기 상태 = 인트로
        SetState(GameState.Intro);
    }

    private void OnDestroy()
    {
        if (startGameButton != null)
            startGameButton.onClick.RemoveListener(OnClickStartGame);

        if (fetchDogButton != null)
            fetchDogButton.onClick.RemoveListener(OnClickFetchDog);

        if (submitGuessButton != null)
            submitGuessButton.onClick.RemoveListener(OnClickSubmitGuess);

        if (playAgainButton != null)
            playAgainButton.onClick.RemoveListener(OnClickPlayAgain);

        if (goToVoiceLetterButton != null)
            goToVoiceLetterButton.onClick.RemoveListener(OnClickGoToVoiceLetter);
    }

    // ====== 4. 상태 전환 ======
    private void SetState(GameState newState)
    {
        _state = newState;

        // 패널 on/off
        if (introPanel != null)
            introPanel.SetActive(_state == GameState.Intro);

        if (gamePanel != null)
            gamePanel.SetActive(
                _state == GameState.Ready ||
                _state == GameState.LoadingDog ||
                _state == GameState.WaitingPlayerGuess ||
                _state == GameState.ShowingResult
            );

        if (voiceLetterPanel != null)
            voiceLetterPanel.SetActive(_state == GameState.VoiceLetter);

        // 상태별 UI 설정
        switch (_state)
        {
            case GameState.Intro:
                SetStatus("버튼을 눌러 게임을 시작하세요!");
                break;

            case GameState.Ready:
                SetStatus("강아지 게임 시작! \n아래 버튼을 눌러 랜덤 강아지를 불러오세요.");
                if (answerText != null) answerText.text = string.Empty;
                if (guessInput != null) guessInput.text = string.Empty;

                if (fetchDogButton != null)        fetchDogButton.interactable = true;
                if (submitGuessButton != null)     submitGuessButton.interactable = false;
                if (playAgainButton != null)       playAgainButton.interactable = false;
                if (goToVoiceLetterButton != null) goToVoiceLetterButton.interactable = true;
                break;

            case GameState.LoadingDog:
                SetStatus("랜덤 강아지를 불러오는 중...");
                if (answerText != null) answerText.text = string.Empty;
                if (guessInput != null) guessInput.text = string.Empty;

                if (fetchDogButton != null)        fetchDogButton.interactable = false;
                if (submitGuessButton != null)     submitGuessButton.interactable = false;
                if (playAgainButton != null)       playAgainButton.interactable = false;
                if (goToVoiceLetterButton != null) goToVoiceLetterButton.interactable = false;
                break;

            case GameState.WaitingPlayerGuess:
                SetStatus("강아지 품종을 입력해보세요!");
                if (fetchDogButton != null)        fetchDogButton.interactable = false;
                if (submitGuessButton != null)     submitGuessButton.interactable = true;
                if (playAgainButton != null)       playAgainButton.interactable = false;
                if (goToVoiceLetterButton != null) goToVoiceLetterButton.interactable = false;
                break;

            case GameState.ShowingResult:
                if (fetchDogButton != null)        fetchDogButton.interactable = false;
                if (submitGuessButton != null)     submitGuessButton.interactable = false;
                if (playAgainButton != null)       playAgainButton.interactable = true;
                if (goToVoiceLetterButton != null) goToVoiceLetterButton.interactable = true;
                break;

            case GameState.VoiceLetter:
                SetStatus("이제 강아지에게 영상 편지를 보내볼까요?");
                break;
        }
    }

    private void SetStatus(string msg)
    {
        if (statusText != null)
            statusText.text = msg;

        Debug.Log("[DogGuessGame] " + msg);
    }

    // ====== 5. 버튼 콜백 ======

    // 5-1. 인트로 Start 버튼: 패널만 전환
    private void OnClickStartGame()
    {
        if (_isBusy) return;
        SetState(GameState.Ready);
    }

    // 5-2. 게임 패널의 "랜덤 강아지 생성" 버튼
    private void OnClickFetchDog()
    {
        if (_isBusy) return;
        StartCoroutine(GameRoundRoutine());
    }

    // 5-3. 다시하기 버튼
    private void OnClickPlayAgain()
    {
        if (_isBusy) return;
        StartCoroutine(GameRoundRoutine());
    }

    // 5-4. 정답 제출 버튼
    private void OnClickSubmitGuess()
    {
        if (_isBusy) return;
        if (_state != GameState.WaitingPlayerGuess) return;
        if (guessInput == null) return;

        string playerGuess = guessInput.text;
        if (string.IsNullOrWhiteSpace(playerGuess))
        {
            SetStatus("먼저 품종 이름을 입력해 주세요.");
            return;
        }

        EvaluateGuess(playerGuess);
    }

    // 5-5. 영상 편지 버튼
    private void OnClickGoToVoiceLetter()
    {
        if (_isBusy) return;

        SetState(GameState.VoiceLetter);

        // 품종 정보를 VoiceLetterController에 넘겨서 안내 메시지 등에 활용
        if (voiceLetterController != null && !string.IsNullOrEmpty(_currentAiBreed))
        {
            voiceLetterController.OnDogBreedReady(_currentAiBreed);
        }
    }

    // ====== 6. 한 판 게임 루틴 ======
    private IEnumerator GameRoundRoutine()
    {
        _isBusy = true;
        SetState(GameState.LoadingDog);

        _currentDogTex = null;
        _currentAiBreed = null;

        // 1) Dog API에서 랜덤 강아지 이미지 받기
        string error = null;

        yield return StartCoroutine(
            DogApiService.FetchRandomDogTexture(
                (tex, url) =>
                {
                    _currentDogTex = tex;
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
            _isBusy = false;
            yield break;
        }

        // 2) UI에 강아지 표시 (+ 비율 맞추기)
        if (dogImage != null && _currentDogTex != null)
        {
            ApplyDogTextureWithFit(_currentDogTex);
        }

        // 3) Gemini Vision으로 품종 분석
        SetStatus("AI가 강아지 품종을 생각하는 중...");

        string breed = null;
        error = null;

        yield return StartCoroutine(
            GeminiVisionClient.AnalyzeDogBreed(
                _currentDogTex,
                result => breed = result,
                err => error = err
            )
        );

        if (!string.IsNullOrEmpty(error))
        {
            SetStatus(error);
            _isBusy = false;
            yield break;
        }

        _currentAiBreed = breed;
        Debug.Log("[DogGuessGame] AI Breed = " + _currentAiBreed);

        // 4) 플레이어 입력 대기
        SetState(GameState.WaitingPlayerGuess);
        _isBusy = false;
    }

    // ====== 7. 정답 판정 로직 ======
    private void EvaluateGuess(string playerGuessRaw)
    {
        if (string.IsNullOrEmpty(_currentAiBreed))
        {
            SetStatus("AI 품종 정보가 아직 없습니다.");
            return;
        }

        string player = playerGuessRaw.Trim().ToLowerInvariant();
        string ai = _currentAiBreed.Trim().ToLowerInvariant();

        bool isCorrect =
            ai == player ||
            ai.Contains(player) ||
            player.Contains(ai);

        if (answerText != null)
        {
            answerText.text =
                $"AI 품종: {_currentAiBreed}\n" +
                $"플레이어 답: {playerGuessRaw}\n\n" +
                (isCorrect ? "결과: 정답입니다! 🎉" : "결과: 아쉽지만 틀렸습니다. 😢");
        }

        SetStatus("정답 확인 완료!");
        SetState(GameState.ShowingResult);
    }

    // ====== 8. RawImage/부모 크기에 맞춰 비율 유지해서 넣기 ======
    private void ApplyDogTextureWithFit(Texture2D tex)
    {
        if (dogImage == null || tex == null) return;

        dogImage.texture = tex;

        if (dogImageFitter != null)
        {
            // 부모 Rect 안에 비율 유지해서 꽉 차게
            dogImageFitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            dogImageFitter.aspectRatio = (float)tex.width / tex.height;
        }
    }
}
