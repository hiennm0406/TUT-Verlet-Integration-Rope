using UnityEngine;
using System.Collections.Generic;
using UnityEngine.InputSystem;
using System.Collections;

[RequireComponent(typeof(LineRenderer))]
public class RopeVerlet : MonoBehaviour
{
    [Header("Rope")]
    [SerializeField] private int _numOfRopeSegments = 35;
    [SerializeField] private float _ropeSegmentLength = 0.25f;

    [Header("Physics")]
    [SerializeField] private Vector2 _gravityForce = new Vector2(0f, -2f);
    [SerializeField] private float _dampingFactor = 0.98f; // Adjust as needed

    [Header("Constraints")]
    [SerializeField] private int _numOfConstraintRuns = 50;

    [Header("Rope Shooting Stats")]
    public GameObject GrapplePointObj;
    public float RopeShootSpeed = 5f;
    public float RopeRetractSpeed = 50f;
    public float StartingParabolaWidth = 0.1f;
    public float StartingParabolaDepth = 0.25f;

    private LineRenderer _lineRenderer;
    private List<RopeSegment> _ropeSegments = new List<RopeSegment>();

    private Vector3 _ropeStartPoint;

    private bool _isInitialized;

    public Transform AnchoredRopeTransform { get; set; }
    private bool _isAnchoredToPoint;
    private Vector2 _endAnchoredPoint;

    private GameObject _spawnedGrappleObj;
    private bool _isShooting;
    private bool _isRetracting;

    private Guy _guy;

    private void Awake()
    {
        _guy = GetComponentInParent<Guy>();
    }

    public void Init(Transform anchoredTransform, Vector3 hitPoint)
    {
        AnchoredRopeTransform = anchoredTransform;           

        InitializeVisuals();

        //initialize the last point to start at the tip of the gun as well
        RopeSegment lastSegment = _ropeSegments[_ropeSegments.Count - 1];
        lastSegment.CurrentPosition = AnchoredRopeTransform.position;
        _ropeSegments[_ropeSegments.Count -1] = lastSegment;

        gameObject.SetActive(true);

        _endAnchoredPoint = hitPoint;

        StartCoroutine(ShootRope(hitPoint));
    }

    private IEnumerator ShootRope(Vector3 hitPoint)
    {
        _isShooting = true;
        _spawnedGrappleObj = Instantiate(GrapplePointObj, AnchoredRopeTransform.position, Quaternion.identity);

        RopeSegment lastSegment = _ropeSegments[_ropeSegments.Count - 1];
        lastSegment.CurrentPosition = AnchoredRopeTransform.position;
        _ropeSegments[_ropeSegments.Count-1] = lastSegment;

        //lerp the segement towards the hitPoint
        float distance = Vector2.Distance(hitPoint, _spawnedGrappleObj.transform.position);

        while (distance > 0.05)
        {
            _spawnedGrappleObj.transform.position = Vector2.MoveTowards(_spawnedGrappleObj.transform.position, hitPoint, (Time.fixedDeltaTime * RopeShootSpeed));

            distance = Vector2.Distance(hitPoint, _spawnedGrappleObj.transform.position);
            yield return new WaitForFixedUpdate();
        }

        _isShooting = false;
        _isAnchoredToPoint = true;

        Destroy(_spawnedGrappleObj);
    }

    public void RetractRope()
    {
        if (!_isAnchoredToPoint || _isShooting)
            return;

        StartCoroutine(RetractRopeCoroutine());
    }

    private IEnumerator RetractRopeCoroutine()
    {
        _isRetracting = true;
        _isAnchoredToPoint = false;

        // Calculate the retract step based on the retract speed and fixed delta time.
        float retractStep = RopeRetractSpeed * Time.deltaTime;

        while (_ropeSegments.Count > 1)
        {
            int lastIndex = _ropeSegments.Count - 1;
            Vector2 lastPos = _ropeSegments[lastIndex].CurrentPosition;
            Vector2 secondLastPos = _ropeSegments[lastIndex - 1].CurrentPosition;
            float distance = Vector2.Distance(lastPos, secondLastPos);

            // If the segment is within the retract step or below the ideal segment length, remove it.
            if (distance <= retractStep || distance < _ropeSegmentLength)
            {
                _ropeSegments.RemoveAt(lastIndex);
                _lineRenderer.positionCount = _ropeSegments.Count;
            }
            else
            {
                // Otherwise, move the last segment by the full retract step.
                RopeSegment lastSegment = _ropeSegments[lastIndex];
                lastSegment.CurrentPosition = Vector2.MoveTowards(lastPos, secondLastPos, retractStep);
                _ropeSegments[lastIndex] = lastSegment;
            }

            yield return null;
        }

        _isRetracting = false;
        _guy.Rope.gameObject.SetActive(false);
    }



    //initialize the starting shape of the rope to make it look more interesting as it shoots out
    private void InitializeVisuals()
    {
        _lineRenderer = GetComponent<LineRenderer>();
        _lineRenderer.positionCount = _numOfRopeSegments;

        _ropeStartPoint = AnchoredRopeTransform.position;

        // Clear existing rope segments if any
        _ropeSegments.Clear();

        // Parameters to control the U shape
        float uWidth = _ropeSegmentLength * _numOfRopeSegments * StartingParabolaWidth; // Total width of the U
        float uDepth = uWidth * StartingParabolaDepth; // How deep the U goes

        for (int i = 0; i < _numOfRopeSegments; i++)
        {
            float t = (float)i / (_numOfRopeSegments - 1); 

            // Create a U shape using a parabola (y = x²)
            float x = (t * 2 - 1) * uWidth; 
            float y = -(x * x) / uWidth * uDepth; 

            // Create the new position relative to the start point
            Vector2 newPosition = _ropeStartPoint + new Vector3(x, y, 0);

            _ropeSegments.Add(new RopeSegment(newPosition));
        }
    }

    private void Update()
    {
        DrawRope();      
    }

    private void FixedUpdate()
    {
        Simulate();

        for (int i = 0; i < _numOfConstraintRuns; i++)
        {
            ApplyConstraints();
        }
    }

    private void DrawRope()
    {
        // Ensure the line renderer has the correct number of points
        _lineRenderer.positionCount = _ropeSegments.Count;

        Vector3[] ropePositions = new Vector3[_ropeSegments.Count];
        for (int i = 0; i < _ropeSegments.Count; i++)
        {
            ropePositions[i] = _ropeSegments[i].CurrentPosition;
        }

        _lineRenderer.SetPositions(ropePositions);
    }


    private void Simulate()
    {
        for (int i = 0; i < _ropeSegments.Count; i++)
        {
            Vector2 velocity = (_ropeSegments[i].CurrentPosition - _ropeSegments[i].OldPosition) * _dampingFactor;
            RopeSegment segment = _ropeSegments[i];

            segment.OldPosition = segment.CurrentPosition;
            segment.CurrentPosition += velocity;

            if (!_isRetracting)
                segment.CurrentPosition += _gravityForce * Time.fixedDeltaTime;

            _ropeSegments[i] = segment;
        }
    }


    private void ApplyConstraints()
    {
        // Fix the first point to the end of the gun
        RopeSegment firstSegment = _ropeSegments[0];
        firstSegment.CurrentPosition = AnchoredRopeTransform.position;
        _ropeSegments[0] = firstSegment;

        //fidx the last point to the invisible grapple object (and then the wall once we hit it)
        if (!_isRetracting)
        {
            RopeSegment lastSegment = _ropeSegments[_ropeSegments.Count - 1];
            if (!_isAnchoredToPoint && _spawnedGrappleObj != null)
            {
                lastSegment.CurrentPosition = _spawnedGrappleObj.transform.position;
            }
            else if (_isAnchoredToPoint)
            {
                lastSegment.CurrentPosition = _endAnchoredPoint;
            }
            _ropeSegments[_ropeSegments.Count - 1] = lastSegment;
        }

        for (int i = 0; i < _ropeSegments.Count - 1; i++)
        {
            if (i + 1 >= _ropeSegments.Count)
                continue;

            RopeSegment firstSeg = _ropeSegments[i];
            RopeSegment secondSeg = _ropeSegments[i + 1];

            float dist = (firstSeg.CurrentPosition - secondSeg.CurrentPosition).magnitude;
            float error = Mathf.Abs(dist - _ropeSegmentLength);
            Vector2 changeDir = Vector2.zero;

            if (dist > _ropeSegmentLength)
            {
                changeDir = (firstSeg.CurrentPosition - secondSeg.CurrentPosition).normalized;
            }
            else if (dist < _ropeSegmentLength)
            {
                changeDir = (secondSeg.CurrentPosition - firstSeg.CurrentPosition).normalized;
            }

            Vector2 changeAmount = changeDir * error;

            // Ensure we don't adjust past the bounds
            if (i == 0)
            {
                secondSeg.CurrentPosition += changeAmount;
                _ropeSegments[i + 1] = secondSeg;
            }
            else if (i == _ropeSegments.Count - 2 && !_isRetracting)
            {
                firstSeg.CurrentPosition -= changeAmount;
                _ropeSegments[i] = firstSeg;
            }
            else
            {
                firstSeg.CurrentPosition -= changeAmount * 0.5f;
                secondSeg.CurrentPosition += changeAmount * 0.5f;
                _ropeSegments[i] = firstSeg;
                _ropeSegments[i + 1] = secondSeg;
            }
        }

    }

    public struct RopeSegment
    {
        public Vector2 CurrentPosition;
        public Vector2 OldPosition;

        public RopeSegment(Vector2 pos)
        {
            CurrentPosition = pos;
            OldPosition = pos;
        }
    }
}


