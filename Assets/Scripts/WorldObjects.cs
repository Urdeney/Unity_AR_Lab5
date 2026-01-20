using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Niantic.Lightship.AR.WorldPositioning;
using Niantic.Lightship.AR.XRSubsystems;
using Niantic.Lightship.AR.LocationAR;
using TMPro;
using System;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;
using System.Threading.Tasks;
using UnityEngine.XR.ARFoundation;
using Niantic.Lightship.AR.PersistentAnchors;


[RequireComponent(typeof(ARWorldPositioningManager))]
public class WorldObjects : MonoBehaviour
{
    [SerializeField] private GameObject _possibleObjectPlace;
    [SerializeField] private List<LocationMarkerData> locationMarkersList = new List<LocationMarkerData>();

    [SerializeField] private ARWorldPositioningManager _positioningManager;
    [SerializeField] private ARWorldPositioningObjectHelper _objectHelper;
    [SerializeField] private ARWorldPositioningCameraHelper _cameraHelper;
    [SerializeField] private ARCameraManager _cameraManager;
    [SerializeField] private ARLocationManager _locManager;

    [SerializeField] private GameObject arrowObject;

    [SerializeField] private TMP_Text debugTxt;

    private int current_id = 0;
    private List<GameObject> instantiateObjects = new();
    private bool statusLoading = false;
    // Start is called before the first frame update
    void Start()
    {
        _positioningManager.OnStatusChanged += OnStatusChanged;
        _cameraHelper = _cameraManager.GetComponent<ARWorldPositioningCameraHelper>(); // getting Camera

        _locManager.locationTrackingStateChanged += OnTrackingStatusChanged;
    }

    void Update()
    {
        if (statusLoading)
        {
            if (locationMarkersList.Count == 0 )
            {
                //debugTxt.text = "No Coordinates found";
                return;
            }

            float myLatitude = (float)_cameraHelper.Latitude;
            float myLongitude = (float)_cameraHelper.Longitude;
            float myAltitude = (float)_cameraHelper.Altitude;

            LocationMarkerData nearestMarker = locationMarkersList[0];
            double min_dist = 20000000000.0;
            foreach (var marker in locationMarkersList)
            {
                var currnet_dist = Dist(marker.latitude, myAltitude, marker.lontitude, myLongitude);
                if (currnet_dist < min_dist)
                {
                    min_dist = currnet_dist;
                    nearestMarker = marker;
                }
            }

            Vector3 vecToNearestMarker = new Vector3(nearestMarker.latitude - myLatitude, nearestMarker.lontitude - myLongitude, nearestMarker.altitude - myAltitude);
            double vecToNearestMarker_mod = Math.Sqrt(vecToNearestMarker.x * vecToNearestMarker.x + vecToNearestMarker.y * vecToNearestMarker.y + vecToNearestMarker.z * vecToNearestMarker.z);

            Vector3 vecCamera = _cameraHelper.Forward;
            double vecCamera_mod = Math.Sqrt(vecCamera.x * vecCamera.x + vecCamera.y * vecCamera.y + vecCamera.z * vecCamera.z);

            //vecCamera.scalar
            //Vector3 scalarMult = Vector3.Multiply(vecToNearestMarker, vecCamera);
            //double currentAngle = Math.Acos((scalarMult) / (vecToNearestMarker_mod * vecCamera_mod));
            //arrow.transform.rotation = Quaternion.Euler(0, (float) currentAngle, 0);
        }
    } 

    private void OnTrackingStatusChanged(ARLocationTrackedEventArgs status)
    {
        debugTxt.text += "TRACKING Status changed to " + status.Tracking + "\n";
    }

    void OnStatusChanged(WorldPositioningStatus status)
    {
        Debug.Log("Status changed to " + status);  
        debugTxt.text += "Status changed to " + status + "\n";

        if (_positioningManager.IsAvailable)
        {
            StartCoroutine(awaitSomeSec());
        }
    }

    IEnumerator awaitSomeSec()
    {
        _cameraHelper = _cameraManager.GetComponent<ARWorldPositioningCameraHelper>();
        yield return new WaitForSeconds(1.0f);
        statusLoading = true;

        float myLatitude = (float)_cameraHelper.Latitude;
        float myLongitude = (float)_cameraHelper.Longitude;
        float myAltitude = (float)_cameraHelper.Altitude;

        debugTxt.text += "----My coordinates!!" + myLatitude + " " + myLatitude + " " + myAltitude + "\n";
        debugTxt.text += "Trying read data from PlayerPrefs\n";
        while (PlayerPrefs.HasKey(current_id.ToString()))
        {

            float readLat = PlayerPrefs.GetFloat(current_id.ToString());
            current_id++;

            float readLon = PlayerPrefs.GetFloat(current_id.ToString());
            current_id++;

            float readAlt = PlayerPrefs.GetFloat(current_id.ToString());
            current_id++;

            double DistResult = Dist(myLatitude, readLat, myLongitude, readLon);

            if (DistResult < 50) {
                LocationMarkerData ReadLatLong = new LocationMarkerData(readLat, readLon, readAlt);
                locationMarkersList.Add(ReadLatLong);
            }
        }
        debugTxt.text += "Loaded " + (current_id / 3) + " markers\n";


        foreach (var gpsCoord in locationMarkersList)
        {
            GameObject newObject = Instantiate(_possibleObjectPlace);
            _objectHelper.AddOrUpdateObject(newObject, gpsCoord.latitude, gpsCoord.lontitude, gpsCoord.altitude, Quaternion.identity);
            Debug.Log($"Added {newObject.name} with latitude {gpsCoord.latitude}, longitude {gpsCoord.lontitude} and altitude {gpsCoord.altitude}");
            debugTxt.text += $"Added {newObject.name} with latitude {gpsCoord.latitude}, longitude {gpsCoord.lontitude} and altitude {gpsCoord.altitude}\n";
        }
    }

    double Dist(float lat1, float lat2, float lon1, float lon2)
    {
        double l1 = lat1, l2 = lat2;
        double f1 = lon1, f2 = lon2;
        double del_f = f2 - f1; 
        double del_l = l2 - l1;
        /*
        double d = Math.Acos(Math.Sin(l1) * Math.Sin(l2) + Math.Cos(l1) * Math.Cos(l2) * Math.Cos(f1 - f2));
        double distance = d * 6371 * 1000;
        debugTxt.text += "Dist (deg) =  " + distance + "\n";
        */
        double d = Math.Acos(Math.Sin(DegToRad(l1)) * Math.Sin(DegToRad(l2)) + Math.Cos(DegToRad(l1)) * Math.Cos(DegToRad(l2)) * Math.Cos(DegToRad(f1 - f2)));
        double distance = d * 6371 * 1000;
        debugTxt.text += "Dist (rad) =  " + distance + "\n";
        /*
        d = 2 * Math.Asin(Math.Sqrt((1 - Math.Cos(degToRad(del_l)) + Math.Cos(degToRad(l1)) * Math.Cos(degToRad(l2)) * (1 - Math.Cos(degToRad(del_f)))) / 2));
        distance = d * 6371 * 1000;
        debugTxt.text += "Haversine dist (rad) =  " + distance + "\n";

        d = 2 * Math.Asin(Math.Sqrt((1 - Math.Cos(del_l) + Math.Cos(l1) * Math.Cos(l2) * (1 - Math.Cos(del_f))) / 2));
        distance = d * 6371 * 1000;
        debugTxt.text += "Haversine dist (deg) =  " + distance + "\n";*/

        return distance;
    }

    double DegToRad(double deg)
    {
        return deg * Math.PI / 180;
    }
}

[System.Serializable]
public class LocationMarkerData
{
    public float latitude; // широта
    public float lontitude; // долгота
    public float altitude; // высота
    //public string Timestamp;

    public LocationMarkerData(float lat, float lon, float alt)
    {
        this.latitude = lat;
        this.lontitude = lon;
        this.altitude = alt;
    }

    public LocationMarkerData(float lat, float lon)
    {
        this.latitude = lat;
        this.lontitude = lon;
        this.altitude = 0f;
    }
}
