using System.Collections.Generic;
using UnityEngine;

public class EditableModel : MonoBehaviour
{
    public Material normalMaterial;
    public Material selectedMaterial;
    public Material intersectMaterial;

    [System.NonSerialized]
    public SceneObjectEntry entry;
    private bool isSelected;
    private readonly HashSet<EditableModel> overlapping = new HashSet<EditableModel>();
    private Renderer[] renderers;

    public bool IsIntersecting => overlapping.Count > 0;

    public void InitializeMaterials(Material normal, Material selected, Material intersect)
    {
        normalMaterial = normal;
        selectedMaterial = selected;
        intersectMaterial = intersect;
        renderers = GetComponentsInChildren<Renderer>();
        ApplyVisualState();
    }

    public void Select()
    {
        isSelected = true;
        ApplyVisualState();
    }

    public void Deselect()
    {
        isSelected = false;
        ApplyVisualState();
    }

    private void OnTriggerEnter(Collider other)
    {
        EditableModel otherModel = other.GetComponentInParent<EditableModel>();
        if (otherModel != null && otherModel != this)
        {
            overlapping.Add(otherModel);
            ApplyVisualState();
        }
    }

    private void OnTriggerStay(Collider other)
    {
        EditableModel otherModel = other.GetComponentInParent<EditableModel>();
        if (otherModel != null && otherModel != this && !overlapping.Contains(otherModel))
        {
            overlapping.Add(otherModel);
            ApplyVisualState();
        }
    }

    private void OnTriggerExit(Collider other)
    {
        EditableModel otherModel = other.GetComponentInParent<EditableModel>();
        if (otherModel != null && overlapping.Remove(otherModel))
        {
            ApplyVisualState();
        }
    }

    private void OnDestroy()
    {
        // при удалении объекта снимаем отметку пересечения у соседей
        foreach (EditableModel neighbour in overlapping)
        {
            if (neighbour != null)
                neighbour.RemoveNeighbour(this);
        }
        overlapping.Clear();
    }

    public void RemoveNeighbour(EditableModel model)
    {
        if (overlapping.Remove(model))
            ApplyVisualState();
    }

    public void ApplyVisualState()
    {
        if (renderers == null || renderers.Length == 0)
            renderers = GetComponentsInChildren<Renderer>();

        Material target = normalMaterial;
        if (overlapping.Count > 0 && intersectMaterial != null)
            target = intersectMaterial;
        else if (isSelected && selectedMaterial != null)
            target = selectedMaterial;

        if (target == null)
            return;

        foreach (Renderer r in renderers)
        {
            if (r != null)
                r.sharedMaterial = target;
        }
    }
}
