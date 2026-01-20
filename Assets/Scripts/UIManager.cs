using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class UIManager : MonoBehaviour
{
    [Header("UI Elements")]
    [SerializeField] private Button addButton;
    [SerializeField] private Button clearLogsButton;
    [SerializeField] private Button deleteButton;
    [SerializeField] private Button interactButton;
    [SerializeField] private TMP_Text logsTxtField;

    [Header("Manager")]
    [SerializeField] private GeoMarkerManager markerManager;

    void Start()
    {
        addButton.onClick.AddListener(OnAddButtonPressed);
        clearLogsButton.onClick.AddListener(OnClearLogsButtonPressed);
        deleteButton.onClick.AddListener(OnDeleteButtonPressed);
        interactButton.onClick.AddListener(OnInteractButtonPressed);

        interactButton.gameObject.SetActive(false);
    }

    private void Update()
    {
        
    }


    public void OnAddButtonPressed()
    {
        markerManager.AddMarkerAtCurrentLocation();
        logsTxtField.text += "Added new marker to current location" + "\n";
        Debug.Log("Add new marker!");
    }

    public void OnClearLogsButtonPressed() {
        logsTxtField.text = "";
    }

    public void OnDeleteButtonPressed() {
        markerManager.RemoveLastMarker();
        logsTxtField.text += "Last added marker deleted" + "\n";
        
    }

    public void OnInteractButtonPressed() { 
        //TODO add logic
        logsTxtField.text += "Interaction with marker" + "\n";
    }
}