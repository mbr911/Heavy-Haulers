using UnityEngine;

[DisallowMultipleComponent]
public class LoadingPointMarker : MonoBehaviour
{
    public string label = "تحميل الرمل";
    public Color color = new Color(1f, 0.6f, 0f);
    public float poleHeight = 3f;

    void Start()
    {
        BuildPole();
        BuildLabel();
    }

    void BuildPole()
    {
        var pole = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        pole.name = "LoadingMarkerPole";
        pole.transform.SetParent(transform, false);
        pole.transform.localPosition = new Vector3(0f, poleHeight * 0.5f, 0f);
        pole.transform.localScale = new Vector3(0.3f, poleHeight * 0.5f, 0.3f);

        var rend = pole.GetComponent<Renderer>();
        if (rend != null) rend.material.color = color;

        var col = pole.GetComponent<Collider>();
        if (col != null) Destroy(col);
    }

    void BuildLabel()
    {
        var go = new GameObject("LoadingMarkerLabel");
        go.transform.SetParent(transform, false);
        go.transform.localPosition = new Vector3(0f, poleHeight + 0.5f, 0f);

        var tm = go.AddComponent<TextMesh>();
        tm.text = label;
        tm.characterSize = 0.5f;
        tm.fontSize = 64;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.alignment = TextAlignment.Center;
        tm.color = color;

        go.AddComponent<FaceCamera>();
    }
}
