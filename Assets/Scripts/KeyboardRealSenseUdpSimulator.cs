using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using UnityEngine;

public sealed class KeyboardRealSenseUdpSimulator : MonoBehaviour
{
    [Serializable]
    private sealed class RealSenseZonePacket
    {
        public bool present;
        public string zone;
        public float x;
        public float y;
        public float z;
        public double timestamp;
    }

    [Header("UDP Target")]
    [SerializeField] private string host = "127.0.0.1";
    [SerializeField] private int port = 50000;

    [Header("Send")]
    [SerializeField] private float sendIntervalSeconds = 0.05f;

    [Header("Fake Position")]
    [SerializeField] private float fakeDepthZ = 0.5f;
    [SerializeField] private float fakePositionOffset = 0.1f;

    [Header("Debug")]
    [SerializeField] private bool logDebug = true;

    private UdpClient udpClient;
    private IPEndPoint endPoint;

    private float nextSendTime;

    private bool lastPresent;
    private string lastZone = "NONE";

    private void Start()
    {
        udpClient = new UdpClient();
        endPoint = new IPEndPoint(IPAddress.Parse(host), port);

        Debug.Log($"[KeyboardRealSenseUdpSimulator] Send UDP to {host}:{port}");
        Debug.Log("[KeyboardRealSenseUdpSimulator] Keys: 1=A, 2=B, 3=C, 4=D, Space=CENTER");
    }

    private void Update()
    {
        ReadKeyboard(out bool present, out string zone);

        bool changed = present != lastPresent || zone != lastZone;
        bool intervalReached = Time.unscaledTime >= nextSendTime;

        if (!changed && !intervalReached)
        {
            return;
        }

        SendPacket(present, zone);

        lastPresent = present;
        lastZone = zone;
        nextSendTime = Time.unscaledTime + sendIntervalSeconds;
    }

    private void ReadKeyboard(out bool present, out string zone)
    {
        present = true;

        if (Input.GetKey(KeyCode.Alpha1))
        {
            zone = "A";
            return;
        }

        if (Input.GetKey(KeyCode.Alpha2))
        {
            zone = "B";
            return;
        }

        if (Input.GetKey(KeyCode.Alpha3))
        {
            zone = "C";
            return;
        }

        if (Input.GetKey(KeyCode.Alpha4))
        {
            zone = "D";
            return;
        }

        if (Input.GetKey(KeyCode.Space))
        {
            zone = "CENTER";
            return;
        }

        present = false;
        zone = "NONE";
    }

    private void SendPacket(bool present, string zone)
    {
        Vector3 fakePosition = GetFakePosition(zone);

        RealSenseZonePacket packet = new RealSenseZonePacket
        {
            present = present,
            zone = zone,
            x = fakePosition.x,
            y = fakePosition.y,
            z = fakePosition.z,
            timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() / 1000.0
        };

        string json = JsonUtility.ToJson(packet);
        byte[] data = Encoding.UTF8.GetBytes(json);

        udpClient.Send(data, data.Length, endPoint);

        if (logDebug)
        {
            Debug.Log($"[KeyboardRealSenseUdpSimulator] present={present}, zone={zone}");
        }
    }

    private Vector3 GetFakePosition(string zone)
    {
        switch (zone)
        {
            case "A":
                return new Vector3(0f, -fakePositionOffset, fakeDepthZ);

            case "B":
                return new Vector3(-fakePositionOffset, 0f, fakeDepthZ);

            case "C":
                return new Vector3(0f, fakePositionOffset, fakeDepthZ);

            case "D":
                return new Vector3(fakePositionOffset, 0f, fakeDepthZ);

            case "CENTER":
                return new Vector3(0f, 0f, fakeDepthZ);

            default:
                return Vector3.zero;
        }
    }

    private void OnDisable()
    {
        CloseUdp();
    }

    private void OnDestroy()
    {
        CloseUdp();
    }

    private void CloseUdp()
    {
        udpClient?.Close();
        udpClient = null;
    }
}