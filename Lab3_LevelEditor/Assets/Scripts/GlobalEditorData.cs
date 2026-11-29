using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class SceneObjectEntry
{
    public string customName;
    public string typeId;
    public GameObject instance;
    public Button listButton;
    public Text listButtonText;

    public SceneObjectEntry(string customName, string typeId, GameObject instance, Button listButton, Text listButtonText)
    {
        this.customName = customName;
        this.typeId = typeId;
        this.instance = instance;
        this.listButton = listButton;
        this.listButtonText = listButtonText;
    }

    public void SetDisplayName(string newName)
    {
        customName = newName;
        if (instance != null)
            instance.name = newName;
        if (listButtonText != null)
            listButtonText.text = newName;
    }
}

public static class GlobalEditorData
{
    public static readonly List<SceneObjectEntry> Objects = new List<SceneObjectEntry>();
}

[Serializable]
public class SavedItemData
{
    public string name;
    public string type;
    public Vector3 position;
    public Quaternion rotation;
    public Vector3 scale;
}

[Serializable]
public class SavedSceneContainer
{
    public List<SavedItemData> list = new List<SavedItemData>();
}
