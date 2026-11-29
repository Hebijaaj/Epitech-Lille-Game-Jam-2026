using UnityEngine;
using UnityEngine.SceneManagement;

public class Credits : MonoBehaviour
{
    public float speed = 60f;
    public float times = 30f;
    public string sceneMenu = "Menu";

    private float chrono = 0f;


    // Update is called once per frame
    void Update()
    {
        transform.Translate(Vector3.up * speed * Time.deltaTime);
        chrono += Time.deltaTime;
        if (chrono >= times)
            {
                SceneManager.LoadScene(sceneMenu);
            }
    }
}
