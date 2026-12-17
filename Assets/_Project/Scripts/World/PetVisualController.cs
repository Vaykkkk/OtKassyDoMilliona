using UnityEngine;

// Temporary blockout pet representation. Replace the primitive meshes with proper models later.
public class PetVisualController : MonoBehaviour
{
    private GameObject body;
    private GameObject head;
    private GameObject earLeft;
    private GameObject earRight;
    private GameObject shell;
    private Renderer[] renderers;
    private Vector3 basePosition;
    private float idleOffset;

    private void Start()
    {
        basePosition = transform.localPosition;
        BuildVisual();
        Refresh();
    }

    private void Update()
    {
        if (body == null || !body.activeSelf) return;
        idleOffset += Time.deltaTime * 2f;
        transform.localPosition = basePosition + Vector3.up * (Mathf.Sin(idleOffset) * 0.025f);
        transform.Rotate(Vector3.up, Mathf.Sin(idleOffset * 0.45f) * 8f * Time.deltaTime);
    }

    private void BuildVisual()
    {
        body = CreatePart("Body", PrimitiveType.Sphere, new Vector3(0f, 0.34f, 0f), new Vector3(0.55f, 0.42f, 0.78f));
        head = CreatePart("Head", PrimitiveType.Sphere, new Vector3(0f, 0.56f, 0.31f), new Vector3(0.42f, 0.4f, 0.42f));
        earLeft = CreatePart("EarLeft", PrimitiveType.Sphere, new Vector3(-0.15f, 0.83f, 0.36f), new Vector3(0.14f, 0.2f, 0.13f));
        earRight = CreatePart("EarRight", PrimitiveType.Sphere, new Vector3(0.15f, 0.83f, 0.36f), new Vector3(0.14f, 0.2f, 0.13f));
        shell = CreatePart("Shell", PrimitiveType.Sphere, new Vector3(0f, 0.52f, 0f), new Vector3(0.66f, 0.35f, 0.78f));
        renderers = GetComponentsInChildren<Renderer>(true);
        if (shell != null) shell.SetActive(false);
    }

    private GameObject CreatePart(string partName, PrimitiveType type, Vector3 localPosition, Vector3 localScale)
    {
        GameObject part = GameObject.CreatePrimitive(type);
        part.name = partName;
        part.transform.SetParent(transform, false);
        part.transform.localPosition = localPosition;
        part.transform.localScale = localScale;
        Collider collider = part.GetComponent<Collider>();
        if (collider != null) Destroy(collider);
        return part;
    }

    public void Refresh()
    {
        GameSaveData data = GameSession.GetData();
        if (renderers == null || renderers.Length == 0)
        {
            renderers = GetComponentsInChildren<Renderer>(true);
        }

        bool owned = data != null && data.petOwned;
        for (int i = 0; i < renderers.Length; i++)
            renderers[i].enabled = owned;

        if (!owned || body == null) return;

        Color bodyColor = new Color(0.65f, 0.48f, 0.34f);
        if (data.petType == "Кот") bodyColor = new Color(0.62f, 0.60f, 0.56f);
        else if (data.petType == "Собака") bodyColor = new Color(0.58f, 0.37f, 0.23f);
        else if (data.petType == "Попугай") bodyColor = new Color(0.22f, 0.68f, 0.35f);
        else if (data.petType == "Хомяк") bodyColor = new Color(0.78f, 0.62f, 0.43f);
        else if (data.petType == "Черепаха") bodyColor = new Color(0.38f, 0.52f, 0.32f);
        else if (data.petType == "Таракан") bodyColor = new Color(0.22f, 0.15f, 0.10f);

        SetColor(body, bodyColor);
        SetColor(head, bodyColor);
        SetColor(earLeft, data.petType == "Попугай" ? new Color(0.95f, 0.72f, 0.12f) : bodyColor * 0.85f);
        SetColor(earRight, data.petType == "Попугай" ? new Color(0.95f, 0.72f, 0.12f) : bodyColor * 0.85f);
        if (shell != null)
        {
            shell.SetActive(data.petType == "Черепаха");
            SetColor(shell, new Color(0.18f, 0.32f, 0.18f));
        }

        if (data.petType == "Хомяк")
        {
            body.transform.localScale = new Vector3(0.42f, 0.34f, 0.48f);
            head.transform.localScale = new Vector3(0.36f, 0.34f, 0.35f);
        }
        else if (data.petType == "Черепаха")
        {
            body.transform.localScale = new Vector3(0.52f, 0.26f, 0.7f);
            head.transform.localScale = new Vector3(0.25f, 0.22f, 0.28f);
        }
        else
        {
            body.transform.localScale = new Vector3(0.55f, 0.42f, 0.78f);
            head.transform.localScale = new Vector3(0.42f, 0.4f, 0.42f);
        }
    }

    private void SetColor(GameObject part, Color color)
    {
        if (part == null) return;
        Renderer renderer = part.GetComponent<Renderer>();
        if (renderer == null) return;
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        if (shader != null)
        {
            Material material = renderer.material;
            if (material == null)
            {
                material = new Material(shader);
                renderer.material = material;
            }
            material.color = color;
            if (material.HasProperty("_BaseColor"))
                material.SetColor("_BaseColor", color);
        }
    }
}
