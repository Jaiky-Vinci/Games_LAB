using UnityEngine;

public class Dot : MonoBehaviour
{
    [SerializeField] private float sidePadding = 0.2f;
    [SerializeField] private float topPadding = 1.2f;
    [SerializeField] private float bottomPadding = 2.2f;

    private SpriteRenderer sr;
    private Camera mainCam;

    private void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        mainCam = Camera.main;
    }

    public void MoveToRandomPosition()
    {
        if (mainCam == null) mainCam = Camera.main;

        Vector3 bottomLeft = mainCam.ViewportToWorldPoint(new Vector3(0f, 0f, 0f));
        Vector3 topRight   = mainCam.ViewportToWorldPoint(new Vector3(1f, 1f, 0f));

        float halfW = sr != null ? sr.bounds.extents.x : 0.5f;
        float halfH = sr != null ? sr.bounds.extents.y : 0.5f;

        float minX = bottomLeft.x + halfW + sidePadding;
        float maxX = topRight.x - halfW - sidePadding;
        float minY = bottomLeft.y + halfH + bottomPadding;
        float maxY = topRight.y - halfH - topPadding;

        float x = Random.Range(minX, maxX);
        float y = Random.Range(minY, maxY);

        transform.position = new Vector2(x, y);
    }
}