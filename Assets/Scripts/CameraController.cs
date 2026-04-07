using System.IO.Ports;
using System.Threading;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class CameraController : MonoBehaviour
{
    SerialPort serial;
    Thread serialThread;

    string latestLine = null;
    bool hasNewData = false;
    bool isRunning = true;

    Camera cam;

    public Camera captureCamera;
    public Transform skyViewPoint;
    public RenderTexture renderTexture;
    public PhotoEvaluator photoEvaluator;
    public TimerManager timerManager;

    public TMP_Text calibrationText;
    public RawImage previewImage;
    public TMP_Text previewScore;

    public float previewDuration = 1.0f;

    float centerX;
    float centerY;

    public bool isCalibrated = false;

    float deadZone = 50;

    float Xsensitivity = 0.003f;
    float Ysensitivity = 0.002f;

    float verticalAngle = 0f;

    float minPitch = -60f;
    float maxPitch = 60f;

    float zoomSpeed = 0.01f;

    float minFOV = 15f;
    float maxFOV = 60f;

    int lastEncoder = 0;

    void Start()
    {
        cam = Camera.main;

        serial = new SerialPort("COM4", 115200);

        serial.DtrEnable = true;
        serial.RtsEnable = true;

        serial.ReadTimeout = 50;

        serial.Open();

        serialThread = new Thread(ReadSerialThread);
        serialThread.Start();

        calibrationText.text =
        "Hold a Controller\nPress Button";

        SetPreviewVisible(false);
    }

    void ReadSerialThread()
    {
        while (isRunning)
        {
            try
            {
                string line = serial.ReadLine();

                latestLine = line;

                hasNewData = true;
            }
            catch { }
        }
    }

    void Update()
    {
        if (!serial.IsOpen) return;

        if (!hasNewData) return;

        hasNewData = false;

        string line = latestLine;

        string[] data = line.Split(',');

        if (data.Length < 5) return;

        if (!int.TryParse(data[0], out int ax)) return;
        if (!int.TryParse(data[1], out int ay)) return;
        if (!int.TryParse(data[2], out int az)) return;
        if (!int.TryParse(data[3], out int button)) return;
        if (!int.TryParse(data[4], out int encoder)) return;

        // キャリブレーション
        if (!isCalibrated)
        {
            if (button == 1)
            {
                centerX = ax;
                centerY = az;
                lastEncoder = encoder;

                isCalibrated = true;

                calibrationText.text =
                "キャリブレーション完了";

                Debug.Log("CALIBRATION COMPLETE");

                calibrationText.enabled = false;

                AudioManager.Instance.PlayBGM();

                timerManager.StartTimer();

                return;
            }

            return;
        }

        // カメラ操作
        if (timerManager.canTakePhoto)
        {
            MoveCamera(ax, az);
            ZoomCamera(encoder);
        }

        // 撮影
        if (button == 1)
        {
            CaptureMeasurement();
        }
    }

    void MoveCamera(int ax, int az)
    {
        float dx = ax - centerX;

        float dy = az - centerY;

        if (Mathf.Abs(dx) > deadZone)
        {
            transform.Rotate(
                0,
                -dx * Xsensitivity,
                0,
                Space.World
            );
        }

        if (Mathf.Abs(dy) > deadZone)
        {
            verticalAngle += dy * Ysensitivity;

            verticalAngle =
            Mathf.Clamp(
                verticalAngle,
                minPitch,
                maxPitch
            );

            transform.localEulerAngles =
            new Vector3(
                verticalAngle,
                transform.localEulerAngles.y,
                0
            );
        }
    }

    void ZoomCamera(int encoder)
    {
        int delta = encoder - lastEncoder;

        lastEncoder = encoder;

        cam.fieldOfView -= -delta * zoomSpeed;

        cam.fieldOfView =
        Mathf.Clamp(
            cam.fieldOfView,
            minFOV,
            maxFOV
        );

        captureCamera.fieldOfView = cam.fieldOfView;
    }

    void CaptureMeasurement()
    {
        if (!timerManager.canTakePhoto)
        {
            Debug.Log("撮影時間外です");
            return;
        }

        StartCoroutine(CaptureCameraOnly());

        AudioManager.Instance.PlaySE(
        AudioManager.Instance.shutterSE);
    }

    System.Collections.IEnumerator CaptureCameraOnly()
    {
        yield return new WaitForEndOfFrame();

        RenderTexture currentRT =
        RenderTexture.active;

        captureCamera.targetTexture =
        renderTexture;

        captureCamera.Render();

        RenderTexture.active =
        renderTexture;

        int cropWidth =
        renderTexture.width / 2;

        int cropHeight =
        renderTexture.height / 2;

        int startX =
        (renderTexture.width - cropWidth) / 2;

        int startY =
        (renderTexture.height - cropHeight) / 2;

        Texture2D image =
        new Texture2D(
            cropWidth,
            cropHeight,
            TextureFormat.RGB24,
            false
        );

        image.ReadPixels(new Rect(startX,startY,cropWidth,cropHeight),0,0);

        image.Apply();

        captureCamera.targetTexture = null;

        RenderTexture.active =
        currentRT;

        byte[] bytes =
        image.EncodeToPNG();

        string folder =
        Application.persistentDataPath
        + "/Captures/";

        if (!System.IO.Directory.Exists(folder))
            System.IO.Directory.CreateDirectory(folder);

        string filename =
        folder +
        "capture_" +
        System.DateTime.Now
        .ToString("yyyyMMdd_HHmmss")
        + ".png";

        System.IO.File.WriteAllBytes(
        filename,
        bytes
        );

        Debug.Log(
        "CAPTURE SAVED: "
        + filename
        );

        ShowPreview(filename);

        photoEvaluator.EvaluatePhoto(image);
    }

    void SetPreviewVisible(bool visible)
    {
        Color c = previewImage.color;

        c.a = visible ? 1f : 0f;

        previewImage.color = c;

        c = previewScore.color;

        c.a = visible ? 1f : 0f;

        previewScore.color = c;
    }

    void ShowPreview(string path)
    {
        if (!System.IO.File.Exists(path))
        {
            Debug.Log("Preview file not found");
            return;
        }

        byte[] bytes =
        System.IO.File.ReadAllBytes(path);

        Texture2D tex =
        new Texture2D(
        2,
        2,
        TextureFormat.RGBA32,
        false
        );

        tex.LoadImage(bytes);

        previewImage.texture = tex;

        SetPreviewVisible(true);

        StartCoroutine(HidePreviewLater());
    }

    System.Collections.IEnumerator HidePreviewLater()
    {
        yield return new WaitForSeconds(
        previewDuration
        );

        SetPreviewVisible(false);
    }

    public void MoveCameraToSky()
    {
        StartCoroutine(
        MoveCameraRoutine()
        );
    }

    System.Collections.IEnumerator MoveCameraRoutine()
    {
        Vector3 startPos =
        transform.position;

        Quaternion startRot =
        transform.rotation;

        Vector3 targetPos =
        skyViewPoint.position;

        Quaternion targetRot =
        skyViewPoint.rotation;

        float time = 0f;

        float duration = 1.0f;

        while (time < duration)
        {
            time += Time.deltaTime;

            transform.position =
            Vector3.Lerp(
            startPos,
            targetPos,
            time / duration
            );

            transform.rotation =
            Quaternion.Slerp(
            startRot,
            targetRot,
            time / duration
            );

            yield return null;
        }
    }

    void OnApplicationQuit()
    {
        isRunning = false;

        if (serialThread != null)
            serialThread.Abort();

        if (serial != null &&
        serial.IsOpen)
            serial.Close();
    }
}