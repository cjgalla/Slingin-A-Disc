using System.Collections.Generic;
using UnityEngine;

public class foliageVisibility : MonoBehaviour
{
    [Header("References")]
    public Transform disc;
    public ThrowController throwController;

    [Header("Visibility Settings")]
    public float canopyPadding = 0.1f;
    public float restoreDelay = 0.15f;

    private LODGroup[] trees;
    private LODGroup hiddenTree;

    private readonly Dictionary<Renderer, bool> originalStates =
        new Dictionary<Renderer, bool>();

    private float clearTimer = 0f;

    void Start()
    {
        // Find all tree LOD groups in the scene
        trees = FindObjectsByType<LODGroup>();
    }

    void LateUpdate()
    {
        // Keep all trees visible while the disc is flying
        if (throwController != null && throwController.HasThrown)
        {
            RestoreTree();
            return;
        }

        if (disc == null || trees == null)
            return;

        Vector3 cameraPosition = transform.position;

        Vector3 toDisc = disc.position - cameraPosition;
        float discDistance = toDisc.magnitude;

        Ray discRay = new Ray(
            cameraPosition,
            discDistance > 0.01f
                ? toDisc.normalized
                : transform.forward
        );

        LODGroup blockingTree = null;
        float nearestDistance = float.MaxValue;

        foreach (LODGroup tree in trees)
        {
            if (tree == null || !tree.gameObject.activeInHierarchy)
                continue;

            LOD[] lods = tree.GetLODs();

            if (lods.Length == 0 || lods[0].renderers.Length == 0)
                continue;

            // Get the bounds of the tree's highest-detail meshes
            Bounds bounds = new Bounds();
            bool foundRenderer = false;

            foreach (Renderer renderer in lods[0].renderers)
            {
                if (renderer == null)
                    continue;

                if (!foundRenderer)
                {
                    bounds = renderer.bounds;
                    foundRenderer = true;
                }
                else
                {
                    bounds.Encapsulate(renderer.bounds);
                }
            }

            if (!foundRenderer)
                continue;

            // Slight padding to account for nearby branches
            bounds.Expand(canopyPadding * 2f);

            float hitDistance = float.MaxValue;

            // Hide a tree if the camera is inside its canopy bounds
            if (bounds.Contains(cameraPosition))
            {
                hitDistance = 0f;
            }
            else
            {
                float distance;

                // Only check between the camera and disc
                if (discDistance > 0.01f &&
                    bounds.IntersectRay(discRay, out distance) &&
                    distance <= discDistance)
                {
                    hitDistance = distance;
                }
            }

            if (hitDistance < nearestDistance)
            {
                nearestDistance = hitDistance;
                blockingTree = tree;
            }
        }

        if (blockingTree != null)
        {
            clearTimer = 0f;

            if (hiddenTree != blockingTree)
            {
                RestoreTree();
                HideTree(blockingTree);
            }
        }
        else if (hiddenTree != null)
        {
            clearTimer += Time.unscaledDeltaTime;

            if (clearTimer >= restoreDelay)
                RestoreTree();
        }
    }

    void HideTree(LODGroup tree)
    {
        hiddenTree = tree;
        originalStates.Clear();

        Renderer[] renderers =
            tree.GetComponentsInChildren<Renderer>(true);

        foreach (Renderer renderer in renderers)
        {
            originalStates[renderer] = renderer.forceRenderingOff;
            renderer.forceRenderingOff = true;
        }
    }

    void RestoreTree()
    {
        foreach (var entry in originalStates)
        {
            if (entry.Key != null)
                entry.Key.forceRenderingOff = entry.Value;
        }

        originalStates.Clear();
        hiddenTree = null;
        clearTimer = 0f;
    }

    void OnDisable()
    {
        RestoreTree();
    }
}