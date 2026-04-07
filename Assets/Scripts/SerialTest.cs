using System.IO.Ports;
using UnityEngine;

public class SerialTest : MonoBehaviour
{
    SerialPort serial;

    void Start()
    {
        serial = new SerialPort("COM4", 115200);

        serial.DtrEnable = true; 
        serial.RtsEnable = true; 

        serial.ReadTimeout = 100;

        serial.Open();

        Debug.Log("connected to COM4");
    }

    void Update()
    {
        if (serial.IsOpen)
        {
            try
            {
                string data = serial.ReadLine();
                Debug.Log(data);
            }
            catch {}
        }
    }
}