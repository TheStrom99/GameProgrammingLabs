using UnityEngine;
using UnityEngine.UI;

public class InfoPanelController : MonoBehaviour
{
    public GameObject panelRoot;
    public InputField nameInputField;
    public Slider rotationSlider;
    public Text rotationValueText;
    public Slider heightSlider;
    public Text heightValueText;
    public Text typeLabelText;
    public Text coordsLabelText;

    private bool suppressCallbacks;

    public void ShowForEntry(SceneObjectEntry entry)
    {
        if (entry == null || entry.instance == null)
        {
            Hide();
            return;
        }

        if (panelRoot != null)
            panelRoot.SetActive(true);

        suppressCallbacks = true;

        if (nameInputField != null)
            nameInputField.text = entry.customName;

        if (typeLabelText != null)
            typeLabelText.text = $"Шаблон: {entry.typeId}";

        float yaw = entry.instance.transform.eulerAngles.y;
        if (rotationSlider != null)
            rotationSlider.value = yaw;
        if (rotationValueText != null)
            rotationValueText.text = $"Поворот Y: {Mathf.RoundToInt(yaw)}°";

        float posY = entry.instance.transform.position.y;
        if (heightSlider != null)
            heightSlider.value = posY;
        if (heightValueText != null)
            heightValueText.text = $"Высота Y: {posY:F2} м";

        RefreshCoordsLabel();
        suppressCallbacks = false;
    }

    public void RefreshCoordsLabel()
    {
        SceneObjectEntry e = EditorCursor.SelectedEntry;
        if (e != null && e.instance != null && coordsLabelText != null)
        {
            Vector3 p = e.instance.transform.position;
            coordsLabelText.text = $"Координаты: ({p.x:F1}; {p.y:F2}; {p.z:F1})";
        }
    }

    public void Hide()
    {
        if (panelRoot != null)
            panelRoot.SetActive(false);
    }

    public void OnNameEdited(string newText)
    {
        if (suppressCallbacks || string.IsNullOrWhiteSpace(newText))
            return;

        if (EditorCursor.SelectedEntry != null)
            EditorCursor.SelectedEntry.SetDisplayName(newText.Trim());
    }

    public void OnRotationSliderChanged(float angle)
    {
        if (suppressCallbacks)
            return;

        EditorCursor.SetRotationY(angle);
        if (rotationValueText != null)
            rotationValueText.text = $"Поворот Y: {Mathf.RoundToInt(angle)}°";
    }

    public void OnHeightSliderChanged(float newY)
    {
        if (suppressCallbacks)
            return;

        EditorCursor.SetHeight(newY);
        if (heightValueText != null)
            heightValueText.text = $"Высота Y: {newY:F2} м";
        RefreshCoordsLabel();
    }

    public void AdjustHeightStep(float delta)
    {
        SceneObjectEntry e = EditorCursor.SelectedEntry;
        if (e == null || e.instance == null)
            return;

        float nextY = Mathf.Clamp(e.instance.transform.position.y + delta, 0f, 6f);
        EditorCursor.SetHeight(nextY);
        ShowForEntry(e);
    }

    public void DeleteSelected()
    {
        SceneObjectEntry target = EditorCursor.SelectedEntry;
        if (target == null)
            return;

        GlobalEditorData.Objects.Remove(target);
        if (target.listButton != null)
            Destroy(target.listButton.gameObject);
        if (target.instance != null)
            Destroy(target.instance);

        EditorCursor.Clear();
        Hide();
    }
}
