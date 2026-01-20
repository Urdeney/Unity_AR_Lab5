using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Niantic.Lightship.AR.WorldPositioning;
using Niantic.Lightship.AR.XRSubsystems;
using TMPro;
using System;
using UnityEngine.UI;
using UnityEngine.XR.ARFoundation;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;
using System.Threading.Tasks;

public class AddNewObject : MonoBehaviour
{
    [Header("Manager")]
    [SerializeField] private WorldObjects worldManager;

    [SerializeField] private ARWorldPositioningObjectHelper _objectHelper;
    [SerializeField] private ARWorldPositioningManager _positioningManager;
    [SerializeField] private ARWorldPositioningCameraHelper _cameraHelper;
    [SerializeField] private ARCameraManager _cameraManager;

    [SerializeField] private Button addNewButton;
    [SerializeField] private Button clearLogButton;
    [SerializeField] private Button deleteAllButton;

    [SerializeField] private GameObject markerObject;
    [SerializeField] private TMP_Text debugTxt;


    private string _savePath;

    private int current_id = 0;

    void Awake() {
        _savePath = Path.Combine(Application.persistentDataPath, "location_markers.json");
    }
    
    // Start is called before the first frame update
    void Start()
    {
        addNewButton.onClick.AddListener(SpawnOnClick);
        clearLogButton.onClick.AddListener(clearlogs);
        deleteAllButton.onClick.AddListener(deleteAllMarkers);

     

        //while (PlayerPrefs.HasKey(current_id.ToString()))
        //{
        //    current_id++;
        //}
    }

     void SpawnOnClick()
    {
        if (_positioningManager.IsAvailable)
        {
            _cameraHelper = _cameraManager.GetComponent<ARWorldPositioningCameraHelper>(); //may be Camera

            float latitude = (float)_cameraHelper.Latitude;
            float longitude = (float)_cameraHelper.Longitude;
            float altitude = (float)_cameraHelper.Altitude;

            PlayerPrefs.SetFloat(current_id.ToString(), latitude);
            current_id++;

            PlayerPrefs.SetFloat(current_id.ToString(), longitude);
            current_id++;

            PlayerPrefs.SetFloat(current_id.ToString(), altitude);
            current_id++;

            PlayerPrefs.Save();

            GameObject newObject = Instantiate(markerObject);
            _objectHelper.AddOrUpdateObject(newObject, latitude, longitude, altitude, Quaternion.identity);

            Debug.Log("Add new marker!");
            debugTxt.text += "Add new marker!\n";
            debugTxt.text += $"!!! Added {newObject.name} with latitude {latitude}, longitude {longitude} and altitude {altitude}\n";
        }
     }

    public void clearlogs()
    {
        debugTxt.text = "";
    }

    public void deleteAllMarkers()
    {
        PlayerPrefs.DeleteAll();
        PlayerPrefs.Save();
        debugTxt.text += "All markers deleted\n";
    }
}
