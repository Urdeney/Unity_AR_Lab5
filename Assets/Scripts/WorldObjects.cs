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


public class WorldObjects : MonoBehaviour
{

    [SerializeField] private GameObject _possibleObjectPlace;
    [SerializeField] private List<LatLong> _latLongs = new();
    [SerializeField] private ARWorldPositioningManager _positioningManager;
    [SerializeField] private ARWorldPositioningObjectHelper _objectHelper;
    [SerializeField] private ARWorldPositioningCameraHelper _cameraHelper;
    [SerializeField] private ARCameraManager _cameraManager;
    [SerializeField] private ARLocationManager _locManager;
    [SerializeField] private GameObject arrow;

    [SerializeField] private TMP_Text debugTxt;
    private int current_id = 0;
    private List<GameObject> instantiateObjects = new();
    private bool statusLodaing = false;
    // Start is called before the first frame update
    void Start()
    {
        _positioningManager.OnStatusChanged += OnStatusChanged;
        _cameraHelper = _cameraManager.GetComponent<ARWorldPositioningCameraHelper>(); //may be Camera

        _locManager.locationTrackingStateChanged += OnTrackingStatusChanged;
    }

    void Update()
    {
        if (statusLodaing)
        {
            if (_latLongs.Count == 0 )
            {
                //debugTxt.text = "No Coordinates found";
                return;
            }

            float myLatitude = (float)_cameraHelper.Latitude;
            float myLongitude = (float)_cameraHelper.Longitude;
            float myAltitude = (float)_cameraHelper.Altitude;

            LatLong nearest_anchor = _latLongs[0];
            double min_dist = 20000000000.0;
            foreach (var anchor in _latLongs)
            {
                var currnet_dist = dist(anchor.lat, myAltitude, anchor.lon, myLongitude);
                if (currnet_dist < min_dist)
                {
                    min_dist = currnet_dist;
                    nearest_anchor = anchor;
                }
            }

            Vector3 vecToNearestAnchor = new Vector3(nearest_anchor.lat - myLatitude, nearest_anchor.lon - myLongitude, nearest_anchor.alt - myAltitude);
            double vecToNearestAnchor_mod = Math.Sqrt(vecToNearestAnchor.x * vecToNearestAnchor.x + vecToNearestAnchor.y * vecToNearestAnchor.y + vecToNearestAnchor.z * vecToNearestAnchor.z);

            Vector3 vecCamera = _cameraHelper.Forward;
            double vecCamera_mod = Math.Sqrt(vecCamera.x * vecCamera.x + vecCamera.y * vecCamera.y + vecCamera.z * vecCamera.z);

            //vecCamera.scalar
            //Vector3 scalarMult = Vector3.Multiply(vecToNearestAnchor, vecCamera);
            //double currentAngle = Math.Acos((scalarMult) / (vecToNearestAnchor_mod * vecCamera_mod));
            //arrow.transform.rotation = Quaternion.Euler(0, (float) currentAngle, 0);
        }
        else
        {
            //debugTxt.text = "status loading failed";
        }
    } 

    private void OnTrackingStatusChanged(ARLocationTrackedEventArgs status)
    {
        debugTxt.text += "TRACKING Status changed to " + status.Tracking + "\n";
    }

    void OnStatusChanged(WorldPositioningStatus status)
    {
        //throw new System.NotImplementedException();
        Debug.Log("Status changed to " + status);  
        debugTxt.text += "Status changed to " + status + "\n";

        if (_positioningManager.IsAvailable)
        {
            StartCoroutine(awaitSomeSec());
        }
    }

    IEnumerator awaitSomeSec()
    {
        _cameraHelper = _cameraManager.GetComponent<ARWorldPositioningCameraHelper>(); //may be Camera
        yield return new WaitForSeconds(1.0f);
        statusLodaing = true;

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

            double dist_result = dist(myLatitude, readLat, myLongitude, readLon);
            if (dist_result < 50) {
                LatLong ReadLatLong = new LatLong(readLat, readLon, readAlt);
                _latLongs.Add(ReadLatLong);
            }
        }
        debugTxt.text += "Loaded " + (current_id / 3) + " anchors\n";


        foreach (var gpsCoord in _latLongs)
        {
            GameObject newObject = Instantiate(_possibleObjectPlace);
            _objectHelper.AddOrUpdateObject(newObject, gpsCoord.lat, gpsCoord.lon, gpsCoord.alt, Quaternion.identity);
            Debug.Log($"Added {newObject.name} with latitude {gpsCoord.lat}, longitude {gpsCoord.lon} and altitude {gpsCoord.alt}");
            debugTxt.text += $"Added {newObject.name} with latitude {gpsCoord.lat}, longitude {gpsCoord.lon} and altitude {gpsCoord.alt}\n";
        }
    }

    double dist(float lat1, float lat2, float lon1, float lon2)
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
        double d = Math.Acos(Math.Sin(degToRad(l1)) * Math.Sin(degToRad(l2)) + Math.Cos(degToRad(l1)) * Math.Cos(degToRad(l2)) * Math.Cos(degToRad(f1 - f2)));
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

    double degToRad(double deg)
    {
        return deg * Math.PI / 180;
    }
}

[System.Serializable]
public struct LatLong
{
    public float lat;
    public float lon;
    public float alt;

    public LatLong(float lat, float lon, float alt)
    {
        this.lat = lat;
        this.lon = lon;
        this.alt = alt;
    }
}
