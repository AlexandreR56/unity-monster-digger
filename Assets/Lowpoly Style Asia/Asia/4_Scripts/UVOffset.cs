using UnityEngine;
using System.Collections;

[RequireComponent(typeof(MeshRenderer))]
public class UVOffset : MonoBehaviour {
    public float scrollSpeed = 0.5f;
    public bool scrollY = true;
    private MeshRenderer meshRenderer;

    void Start() {
        meshRenderer = GetComponent<MeshRenderer>();
    }

    void Update() {
        float offset = Time.time * scrollSpeed;
        meshRenderer.material.mainTextureOffset = scrollY ? new Vector2(offset, 0) : new Vector2(0, offset);
    }
}
