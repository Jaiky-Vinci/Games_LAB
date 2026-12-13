using UnityEngine;
using UnityEngine.UI;
public class TapCounter : MonoBehaviour
{
    [SerializeField] private Text scoreText;
    private int count = 0;
    private void Start()
    {
        UpdateUI();
    }
    public void Increment()
    {
        count++;
        UpdateUI();
    }
    public void Reset()
    {
        count = 0;
        UpdateUI();
    }
    private void UpdateUI()
    {
        scoreText.text = "Счёт: " + count;
    }
}
