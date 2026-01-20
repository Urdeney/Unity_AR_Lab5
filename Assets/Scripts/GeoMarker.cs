using UnityEngine;

[System.Serializable]
public class MarkerData
{
    public double Latitude;
    public double Longitude;
    public string Timestamp;
}

public class GeoMarker : MonoBehaviour
{
    public MarkerData Data;
}