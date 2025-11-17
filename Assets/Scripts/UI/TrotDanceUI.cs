using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class TrotDanceUI : MonoBehaviour
{
    [Header("UI Elements")]
    //public Text titleText;
    //public Text subtitleText;
    public Button startButton;
    //public Image leftImage;
    //public Image centerImage;
    //public Image rightImage;
    public GameObject starPrefab;
    public RectTransform starContainer;

    void Start()
    {
        Debug.Log("TrotDanceUI Start 실행됨"); // 확인용 로그
        // 버튼 이벤트 등록
        startButton.onClick.AddListener(OnStartButtonClicked);

        // 별 효과 생성
        //for (int i = 0; i < 10; i++)
        //{
        //    GameObject star = Instantiate(starPrefab, starContainer);
        //    RectTransform rt = star.GetComponent<RectTransform>();
        //    rt.anchoredPosition = new Vector2(Random.Range(-400f, 400f), Random.Range(-200f, 200f));
        //}
    }
    void OnStartButtonClicked()
    {
        Debug.Log("가보자! 버튼 클릭됨");
        SceneManager.LoadScene("SelectProfile");
    }

        //void Update()
        //{
        //    // 별 회전 또는 반짝임 효과
        //    foreach (Transform child in starContainer)
        //    {
        //        child.Rotate(Vector3.forward * Time.deltaTime * 50f);
        //    }
        //}
}
