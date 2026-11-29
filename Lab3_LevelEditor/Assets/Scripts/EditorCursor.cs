using UnityEngine;

public static class EditorCursor
{
    public static SceneObjectEntry SelectedEntry;
    public static bool IsDraggingExisting;
    public static bool IsPlacingNew;

    public static void Select(SceneObjectEntry entry)
    {
        if (SelectedEntry == entry)
            return;

        if (SelectedEntry != null && SelectedEntry.instance != null)
        {
            EditableModel prev = SelectedEntry.instance.GetComponent<EditableModel>();
            if (prev != null)
                prev.Deselect();
        }

        SelectedEntry = entry;

        if (SelectedEntry != null && SelectedEntry.instance != null)
        {
            EditableModel cur = SelectedEntry.instance.GetComponent<EditableModel>();
            if (cur != null)
                cur.Select();
        }
    }

    public static void Clear()
    {
        Select(null);
        IsDraggingExisting = false;
        IsPlacingNew = false;
    }

    public static void SetHorizontalPosition(Vector3 floorPoint)
    {
        if (SelectedEntry != null && SelectedEntry.instance != null)
        {
            Vector3 cur = SelectedEntry.instance.transform.position;
            SelectedEntry.instance.transform.position = new Vector3(floorPoint.x, cur.y, floorPoint.z);
        }
    }

    public static void SetHeight(float y)
    {
        if (SelectedEntry != null && SelectedEntry.instance != null)
        {
            Vector3 cur = SelectedEntry.instance.transform.position;
            SelectedEntry.instance.transform.position = new Vector3(cur.x, y, cur.z);
        }
    }

    public static void SetRotationY(float angleDeg)
    {
        if (SelectedEntry != null && SelectedEntry.instance != null)
        {
            Vector3 e = SelectedEntry.instance.transform.eulerAngles;
            SelectedEntry.instance.transform.eulerAngles = new Vector3(e.x, angleDeg, e.z);
        }
    }
}
