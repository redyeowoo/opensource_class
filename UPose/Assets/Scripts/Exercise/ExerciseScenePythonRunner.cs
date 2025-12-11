using UnityEngine;
using System.Diagnostics;
using System.IO;
using Debug = UnityEngine.Debug;
using UnityEngine.SceneManagement;

#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
#endif

[ExecuteAlways]
public class ExerciseScenePythonRunner : MonoBehaviour
{
    // 🔹 1) mediapipe 깔려 있는 python.exe 경로로 바꿔줘!
    [SerializeField]
    private string pythonExePath = @"C:\Users\seung\anaconda3\envs\mediapipe\python.exe";

    // 🔹 2) run_mediapipe.py 경로 (지금 그대로)
    [SerializeField]
    private string pythonScriptPath =
        @"C:\Users\seung\mmfit_project\scripts\upose\MotionCapture\mediapipe\run_mediapipe.py";

    // 실행을 트리거할 씬 이름 (원하면 에디터에서 바꿀 수 있음)
    [SerializeField]
    private string targetSceneName = "ExerciseScene";

#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
    void Start()
    {
        // Play 모드에서만 Start() 시 실행 (에디터에서 씬 열 때는 sceneOpened 이벤트로 처리)
        if (Application.isPlaying)
            RunPython();
    }

    // 트래킹용 프로세스 핸들
    private Process pythonProcess = null;

    private void OnEnable()
    {
#if UNITY_EDITOR
        EditorSceneManager.sceneOpened += OnSceneOpened;
#endif
        // 런타임에서 씬 로드 이벤트도 구독
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
#if UNITY_EDITOR
        EditorSceneManager.sceneOpened -= OnSceneOpened;
#endif
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void RunPython()
    {
        // 이미 실행 중이면 중복 시작하지 않음
        if (pythonProcess != null && !pythonProcess.HasExited)
        {
            Debug.Log("[PythonRunner] Python 프로세스가 이미 실행 중입니다.");
            return;
        }
        if (!File.Exists(pythonExePath))
        {
            Debug.LogError($"[PythonRunner] python.exe 경로가 잘못됐어요: {pythonExePath}");
            return;
        }

        if (!File.Exists(pythonScriptPath))
        {
            Debug.LogError($"[PythonRunner] 스크립트 경로가 잘못됐어요: {pythonScriptPath}");
            return;
        }

        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = pythonExePath,
                Arguments = $"\"{pythonScriptPath}\"",
                WorkingDirectory = Path.GetDirectoryName(pythonScriptPath),
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = false,   // 콘솔창 보고 싶으면 false 유지
            };

            var proc = new Process();
            proc.StartInfo = psi;
            pythonProcess = proc;

            proc.OutputDataReceived += (sender, e) =>
            {
                if (!string.IsNullOrEmpty(e.Data))
                    Debug.Log("[PYTHON OUT] " + e.Data);
            };

            proc.ErrorDataReceived += (sender, e) =>
            {
                if (string.IsNullOrEmpty(e.Data))
                    return;

                var data = e.Data;

                // absl 초기화 경고는 치명적이지 않으므로 경고로 처리
                if (data.Contains("absl::InitializeLog") ||
                    data.Contains("All log messages before absl::InitializeLog") ||
                    data.Contains("_warn_preinit_stderr"))
                {
                    Debug.LogWarning("[PYTHON] " + data);
                    return;
                }

                // TensorFlow/TFLite 관련 정보/경고 중 일부는 정상 동작의 정보성 메시지임
                if (data.Contains("Feedback manager requires a model") ||
                    data.Contains("inference_feedback_manager.cc") ||
                    data.Contains("Created TensorFlow Lite") ||
                    data.Contains("XNNPACK delegate") ||
                    data.TrimStart().StartsWith("INFO:"))
                {
                    Debug.Log("[PYTHON OUT] " + data);
                    return;
                }

                // 경고 패턴(예: W0000 ...)는 경고로 처리
                var trimmed = data.TrimStart();
                if (trimmed.Length > 0 && (trimmed[0] == 'W' || trimmed[0] == 'w'))
                {
                    Debug.LogWarning("[PYTHON] " + data);
                    return;
                }

                // 그 외는 에러로 처리
                Debug.LogError("[PYTHON ERR] " + data);
            };

            proc.Start();
            proc.BeginOutputReadLine();
            proc.BeginErrorReadLine();

            Debug.Log($"[PythonRunner] Python 실행 시작: {pythonExePath} {pythonScriptPath}");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[PythonRunner] Python 실행 실패: {e.Message}");
        }
    }

    // 에디터/플레이 모드 종료 시 실행중인 파이썬 프로세스 정리
    private void TryStopPythonProcess()
    {
        try
        {
            if (pythonProcess != null && !pythonProcess.HasExited)
            {
                pythonProcess.Kill();
                pythonProcess.WaitForExit(500);
                pythonProcess.Dispose();
            }
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("[PythonRunner] Python 프로세스 정리 실패: " + e.Message);
        }
        pythonProcess = null;
    }

    private void OnDestroy()
    {
        TryStopPythonProcess();
    }

    private void OnApplicationQuit()
    {
        TryStopPythonProcess();
    }
#endif

#if UNITY_EDITOR
    private void OnSceneOpened(UnityEngine.SceneManagement.Scene scene, OpenSceneMode mode)
    {
        // 에디터에서 씬을 열 때, targetSceneName과 일치하면 실행
        if (string.Equals(scene.name, targetSceneName, System.StringComparison.OrdinalIgnoreCase))
            RunPython();
    }

    // 런타임에서 SceneManager.sceneLoaded 이벤트로 처리
    private void OnSceneLoaded(UnityEngine.SceneManagement.Scene scene, LoadSceneMode mode)
    {
        if (string.Equals(scene.name, targetSceneName, System.StringComparison.OrdinalIgnoreCase))
            RunPython();
    }
#endif
}
