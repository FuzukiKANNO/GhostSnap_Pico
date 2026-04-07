using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class TimerManager : MonoBehaviour
{
    public float timeLimit = 60f;

    float currentTime;

    bool isRunning = false;

    public TMP_Text timerText;

    public PhotoEvaluator photoEvaluator;

    public RawImage bestShotPreview;
    public TMP_Text bestShotScore;
    public TMP_Text bestShotBreakdown;
    public CameraController cameraController;

    public bool canTakePhoto = false;


    public void StartTimer()
    {
        currentTime = timeLimit;

        isRunning = true;
        canTakePhoto = true;
    }


    void Update()
    {
        if (!isRunning) return;

        currentTime -= Time.deltaTime;

        UpdateTimerUI();

        if (currentTime <= 0)
        {
            isRunning = false;
            canTakePhoto = false;

            ShowBestShot();
        }
    }


    void UpdateTimerUI()
    {
        int seconds =
        Mathf.CeilToInt(currentTime);

        int min = seconds / 60;
        int sec=seconds % 60;

        timerText.text =
        min.ToString("00") + ":" + sec.ToString("00");
    }


    void ShowBestShot()
    {
        cameraController.MoveCameraToSky();
        var best =
        photoEvaluator.GetBestShot();

        if (best != null)
        {
            bestShotPreview.texture =
            best.image;
            Color c = bestShotPreview.color;
            c.a = 1f;
            bestShotPreview.color = c;

            bestShotScore.text = $"BEST SHOT!\n{best.totalScore:F0}";
            bestShotBreakdown.text = "Main Subject : \n    " + best.mainAnimalName
                                   + $"\nRarity   × {best.rarityScore:F1}"
                                   + $"\nCenter : {best.centerScore:F0}"
                                   + $"\nSize : {best.sizeScore:F0}"
                                   + $"\nFacing : {best.faceScore:F0}"
                                   + $"\n\nSubBonus : \n   {best.subBonus:F0}";
        }

        Debug.Log("Best shot displayed!");
    }
}