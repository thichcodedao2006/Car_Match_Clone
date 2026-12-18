using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

/*
 * Màn hình Home: nút Play -> chuyển sang PlayScene.
 * PlayScene tự load màn theo GameManager như bình thường.
 *
 * Nút tự nối bằng code, không kéo OnClick trong Inspector.
 * Đợi loadDelay giây (thời gian thật) trước khi chuyển scene để tiếng click kịp phát.
 */
public class HomeMenu : MonoBehaviour
{
    public Button playButton;
    [Tooltip("Tên scene chơi (phải có trong Build Profiles > Scene List)")]
    public string playSceneName = "PlayScene";
    public float loadDelay = 0.15f;

    bool _loading;

    void Awake()
    {
        Time.timeScale = 1f;   // phòng khi rời PlayScene lúc đang dừng
        if (playButton != null) playButton.onClick.AddListener(Play);
    }

    void OnDestroy()
    {
        if (playButton != null) playButton.onClick.RemoveListener(Play);
    }

    public void Play()
    {
        if (_loading) return;
        if (!Application.CanStreamedLevelBeLoaded(playSceneName))
        {
            Debug.LogError($"[HomeMenu] Scene '{playSceneName}' chưa có trong Build Profiles > Scene List.", this);
            return;
        }
        _loading = true;
        StartCoroutine(LoadAfterDelay());
    }

    IEnumerator LoadAfterDelay()
    {
        yield return new WaitForSecondsRealtime(loadDelay);
        SceneManager.LoadScene(playSceneName);
    }
}
