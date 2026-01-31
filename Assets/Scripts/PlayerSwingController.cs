using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D))]
public class PlayerSwingController : MonoBehaviour
{
    public LineRenderer ropeRenderer;
    public LayerMask swingableLayer;
    [SerializeField] private Camera cam;

    [Header("Throw")]
    public float maxRopeDistance = 12f;
    public float ropeThrowSpeed = 30f;
    public float ropeReturnSpeed = 40f;

    [Header("Swing")]
    public float minJointDistance = 1f;
    public float retractSpeed = 6f;

    private DistanceJoint2D _joint;
    private Coroutine _routine;

    private bool _isSwinging;
    private bool _busy;

    private Vector3 _ropeEnd;          // rope ucunun current position’ı
    private Vector3 _ropeAttachPoint;  // tutunduğu nokta

    void Awake()
    {
        if (ropeRenderer == null)
        {
            ropeRenderer = gameObject.AddComponent<LineRenderer>();
            ropeRenderer.positionCount = 2;
            ropeRenderer.material = new Material(Shader.Find("Sprites/Default"));
            ropeRenderer.startWidth = 0.05f;
            ropeRenderer.endWidth = 0.05f;
            ropeRenderer.sortingOrder = 999;
        }

        ropeRenderer.useWorldSpace = true;
        ropeRenderer.enabled = false;
    }

    void Update()
    {
        if (Mouse.current == null) return;

        if (Mouse.current.leftButton.wasPressedThisFrame && !_busy)
        {
            Vector2 mouseWorld = GetMouseWorld();

            StartWeb(mouseWorld);
        }

        if (Mouse.current.leftButton.wasReleasedThisFrame && _isSwinging)
        {
            StopSwing();
        }

        if (ropeRenderer.enabled)
        {
            // rope başlangıcı her frame player
            ropeRenderer.SetPosition(0, GetRopeStart());
            ropeRenderer.SetPosition(1, _ropeEnd);
        }
    }

    private Vector3 GetRopeStart()
    {
        Vector3 p = transform.position;
        p.z = 0f;
        return p;
    }

    private void StartWeb(Vector2 targetWorld)
    {
        if (_routine != null) StopCoroutine(_routine);
        StopSwing();

        _routine = StartCoroutine(WebRoutine(targetWorld));
    }
    private Vector2 GetMouseWorld()
    {
        if (cam == null) return Vector2.zero;

        Vector2 mouseScreen = Mouse.current.position.ReadValue();

        // Kamera ile 2D plane arasındaki mesafe
        float zDist = -cam.transform.position.z;

        Vector3 world = cam.ScreenToWorldPoint(new Vector3(mouseScreen.x, mouseScreen.y, zDist));
        return world;
    }

    private IEnumerator WebRoutine(Vector2 targetWorld)
    {
        _busy = true;

        Vector3 start = GetRopeStart();
        Vector2 dir = (targetWorld - (Vector2)start).normalized;

        ropeRenderer.enabled = true;
        _ropeEnd = start;

        float traveled = 0f;
        bool attached = false;

        // THROW: web ucu ileri giderken collision kontrol et
        while (traveled < maxRopeDistance)
        {
            float step = ropeThrowSpeed * Time.deltaTime;
            traveled += step;

            Vector3 next = start + (Vector3)(dir * traveled);
            next.z = 0f;

            // segment cast: start->next arası çarptı mı
            RaycastHit2D hit = Physics2D.Linecast(_ropeEnd, next, swingableLayer);

            _ropeEnd = next;

            if (hit.collider != null)
            {
                attached = true;
                _ropeAttachPoint = hit.point;
                _ropeAttachPoint.z = 0f;
                _ropeEnd = _ropeAttachPoint;
                break;
            }

            yield return null;
        }

        if (!attached)
        {
            // MISS: geri sar
            while (Vector3.Distance(_ropeEnd, start) > 0.05f)
            {
                _ropeEnd = Vector3.MoveTowards(_ropeEnd, start, ropeReturnSpeed * Time.deltaTime);
                yield return null;
            }

            ropeRenderer.enabled = false;
            _busy = false;
            yield break;
        }

        // ATTACH: joint oluştur
        EnsureJoint();
        _joint.connectedAnchor = _ropeAttachPoint;
        _joint.autoConfigureDistance = false;
        _joint.enableCollision = true;
        _joint.distance = Vector2.Distance(transform.position, _ropeAttachPoint);

        _isSwinging = true;

        // retract hissi
        while (_joint != null && _joint.distance > minJointDistance)
        {
            _joint.distance = Mathf.MoveTowards(_joint.distance, minJointDistance, retractSpeed * Time.deltaTime);
            yield return null;
        }

        _busy = false;
    }

    private void EnsureJoint()
    {
        if (_joint != null) return;

        _joint = gameObject.AddComponent<DistanceJoint2D>();
        _joint.autoConfigureConnectedAnchor = false;
    }

    private void StopSwing()
    {
        _isSwinging = false;

        if (_joint != null)
        {
            Destroy(_joint);
            _joint = null;
        }

        ropeRenderer.enabled = false;
    }
}
