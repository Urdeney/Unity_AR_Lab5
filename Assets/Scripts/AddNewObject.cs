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
    [SerializeField] private ARWorldPositioningObjectHelper _objectHelper;
    [SerializeField] private ARWorldPositioningManager _positioningManager;
    [SerializeField] private ARWorldPositioningCameraHelper _cameraHelper;
    [SerializeField] private ARCameraManager _cameraManager;
    [SerializeField] private Button addNew;
    [SerializeField] private Button clearLog;
    [SerializeField] private Button deleteAllAnchorsButton;
    [SerializeField] private GameObject _addObjectToWorld;
    [SerializeField] private TMP_Text debugTxt;
    private int current_id = 0;

    // Start is called before the first frame update
    void Start()
    {
        addNew.onClick.AddListener(SpawnOnClick);
        clearLog.onClick.AddListener(clearlogs);
        deleteAllAnchorsButton.onClick.AddListener(deleteAllAnchors);

        while (PlayerPrefs.HasKey(current_id.ToString()))
        {
            current_id++;
        }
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

            GameObject newObject = Instantiate(_addObjectToWorld);
            _objectHelper.AddOrUpdateObject(newObject, latitude, longitude, altitude, Quaternion.identity);
            Debug.Log("Add new anchor!");
            debugTxt.text += "Add new anchor!\n";
            debugTxt.text += $"!!! Added {newObject.name} with latitude {latitude}, longitude {longitude} and altitude {altitude}\n";
        }
     }

    public void clearlogs()
    {
        debugTxt.text = "";
    }

    public void deleteAllAnchors()
    {
        PlayerPrefs.DeleteAll();
        PlayerPrefs.Save();
        debugTxt.text += "All anchors deleted\n";
    }
}
