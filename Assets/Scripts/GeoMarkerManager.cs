using Niantic.Lightship.AR.WorldPositioning;
using Niantic.Lightship.AR.XRSubsystems;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.XR.ARFoundation;

[System.Serializable]
public class MarkerDatabase
{
    public List<MarkerData> Markers = new List<MarkerData>();
}

[RequireComponent(typeof(ARWorldPositioningManager))]
public class GeoMarkerManager : MonoBehaviour
{

    [Header("Settings")]
    [SerializeField] private GameObject markerPrefab;
    [SerializeField] private GameObject arrowMarker;
    [SerializeField] private float maxDistance = 200f;

    [SerializeField] private TMP_Text logsTxtField;

    private ARWorldPositioningManager _wpsManager;
    private ARWorldPositioningObjectHelper _objectHelper;
    private ARWorldPositioningCameraHelper _cameraHelper;
    
    private Camera _arCamera;

    private string _savePath;
    public MarkerDatabase _database;
    private List<GameObject> _activeMarkers = new();

    private bool _isInitialized = false;
    private int _spawnedThisSession = 0;

    public bool IsInitialized => _isInitialized;
    public List<GameObject> ActiveMarkers => _activeMarkers;

    void Awake()
    {
        _arCamera = Camera.main;

        _wpsManager = GetComponent<ARWorldPositioningManager>();
        _objectHelper = GetComponent<ARWorldPositioningObjectHelper>();
        _cameraHelper = FindObjectOfType<ARWorldPositioningCameraHelper>();
        _savePath = Path.Combine(Application.persistentDataPath, "geo_markers.json");
           
        LoadMarkers();
    }

    void OnEnable()
    {
        if (_wpsManager) _wpsManager.OnStatusChanged += OnWPSStatusChanged;
    }

    void OnDisable()
    {
        if (_wpsManager) _wpsManager.OnStatusChanged -= OnWPSStatusChanged;
    }

    private void OnWPSStatusChanged(WorldPositioningStatus status)
    {
        logsTxtField.text += "Status changed to " + status + "\n";

        if (status == WorldPositioningStatus.Available && !_isInitialized)
        {
            _isInitialized = true;
            UpdateVisibleMarkers();
        }
    }

    void Update()
    {
        if (!_isInitialized) return;

        SetupArrowMarker();

        if (Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began)
        {
            Vector2 touchPos = Input.GetTouch(0).position;
            TapOnMarker(touchPos);
        }
    }

    private void SaveMarkers()
    {
        string json = JsonUtility.ToJson(_database, true);
        File.WriteAllText(_savePath, json);
    }

    private void LoadMarkers()
    {
        if (File.Exists(_savePath))
        {
            string json = File.ReadAllText(_savePath);
            _database = JsonUtility.FromJson<MarkerDatabase>(json);
            logsTxtField.text += "Markers data upload. Total count " + _database.Markers.Count +"\n";
        }
        else
        {
            _database = new MarkerDatabase();
        }
    }

    public void AddMarkerAtCurrentLocation()
    {

        if (!_isInitialized)
        {
            return;
        }

        var data = new MarkerData
        {
            Latitude = _cameraHelper.Latitude,
            Longitude = _cameraHelper.Longitude,
            Timestamp = System.DateTime.Now.ToString("o")
        };


        var newObject = Instantiate(markerPrefab, Vector3.zero, Quaternion.identity);
        var geoComp = newObject.GetComponent<GeoMarker>();
        geoComp.Data = data;


        _activeMarkers.Add(newObject);
        _objectHelper.AddOrUpdateObject(
            newObject,
            data.Latitude,
            data.Longitude,
            0,
            Quaternion.identity
        );
      
        StartCoroutine(CheckDistanceAndHide(newObject, data));

        _database.Markers.Add(data);
        SaveMarkers();

    }

    //Удаление самого последнего маркера
    public void RemoveLastMarker()
    {
        if (_database.Markers.Count == 0) {
            logsTxtField.text += "No loaded markers left";
            return;
        }

        var lastMarker = _database.Markers
            .OrderBy(m => m.Timestamp)
            .LastOrDefault();

        if (lastMarker != null)
        {
            // Удаляем из базы данных
            _database.Markers.Remove(lastMarker);

            // Находим и удаляем соответствующий GameObject из сцены
            var markerToRemove = _activeMarkers.FirstOrDefault(m =>
                m != null &&
                m.GetComponent<GeoMarker>()?.Data == lastMarker);

            if (markerToRemove != null)
            {
                _activeMarkers.Remove(markerToRemove);
                Destroy(markerToRemove);
            }
        }
        
    }

    private void UpdateVisibleMarkers()
    {
        foreach (var marker in _activeMarkers)
        {
            if (marker)
            {
                Destroy(marker);
            }
        }
        _activeMarkers.Clear();
        _spawnedThisSession = 0;

        if (_database.Markers.Count == 0)
        {
            return;
        }

        // Cоздаем все маркеры из базы данных
        foreach (var data in _database.Markers)
        {
            var newObject = Instantiate(markerPrefab, Vector3.zero, Quaternion.identity);
            var geoComp = newObject.GetComponent<GeoMarker>();
            geoComp.Data = data;

            _activeMarkers.Add(newObject);
            _spawnedThisSession++;

            _objectHelper.AddOrUpdateObject(newObject, data.Latitude, data.Longitude, 0, Quaternion.identity);

            StartCoroutine(CheckDistanceAndHide(newObject, data));
        }
    }

    // Фильтрация по расстоянию
    private IEnumerator CheckDistanceAndHide(GameObject marker, MarkerData data)
    {
        var wait = new WaitForSeconds(1f);
        bool wasVisible = false;

        while (marker != null)
        {
            if (!marker.activeInHierarchy)
            {
                yield return wait;
                continue;
            }

            float distance = Vector3.Distance(Camera.main.transform.position, marker.transform.position);
            bool inRange = distance <= maxDistance;

            if (inRange && !wasVisible)
            {
                wasVisible = true;
 
            }

            marker.SetActive(inRange);

            yield return wait;
        }
    }

    //Отрисовка подсказки к ближайшему маркеру
    private void SetupArrowMarker() {
        if (!IsInitialized) { return; }

        var lastMarker = _database.Markers
           .OrderBy(m => m.Timestamp)
           .LastOrDefault();

        if (lastMarker == null) { return; }

        var lastActiveMarker = _activeMarkers.FirstOrDefault(m =>
            m != null &&
            m.GetComponent<GeoMarker>()?.Data == lastMarker);

        var targetDirection = (lastActiveMarker.transform.position - _arCamera.transform.position).normalized;
        targetDirection.z = 0f;
        var currentDirection = arrowMarker.transform.forward;

        if (currentDirection != targetDirection)
        {
            float angle = Vector3.Angle(currentDirection, targetDirection);
            Vector3 rotationAxis = Vector3.Cross(currentDirection, targetDirection);
            arrowMarker.transform.Rotate(rotationAxis, angle, Space.World);
        }

    }

    // Взаимодействие с маркером
    private void TapOnMarker(Vector2 screenPos)
    {
        Ray ray = _arCamera.ScreenPointToRay(screenPos);
        if (Physics.Raycast(ray, out RaycastHit hit, Mathf.Infinity))
        {
            var geoMarker = hit.collider.GetComponent<GeoMarker>();
            if (geoMarker != null)
            {
                logsTxtField.text += $"You tapped on a marker with coordinates {geoMarker.Data.Latitude}:{geoMarker.Data.Longitude} ";
                return;
            }
        }
    }

    //// При вхождении в зону маркера
    //public void OnMarkerTapped(GeoMarker marker)
    //{
    //    if (marker == null || marker.Data == null) return;

    //    if (_activeMarkers.Contains(marker.gameObject))
    //    {
    //        _activeMarkers.Remove(marker.gameObject);
    //        Destroy(marker.gameObject);
    //    }

    //    _database.Markers.Remove(marker.Data);
    //    SaveMarkers();
    //}
}