using UnityEngine;
using System.Collections.Generic;
using UnityEngine.InputSystem;

[RequireComponent(typeof(LineRenderer))]
public class RopeDangle : MonoBehaviour
{
    [Header("Rope")]
    [SerializeField] private int _numOfRopeSegments = 35;
    [SerializeField] private float _ropeSegmentLength = 0.25f;

    [Header("Additional Options")]
    [SerializeField] private bool _addBeads = false;
    [SerializeField] private GameObject _beadObject;
    [SerializeField] private Vector3 _beadSize = new Vector3(0.25f, 0.25f, 0.25f);

    [Header("Physics")]
    [SerializeField] private Vector2 _gravityForce = new Vector2(0f, -1f);
    [SerializeField] private LayerMask _collisionMask;
    [SerializeField] private float _collisionRadius = 0.1f;
    [SerializeField] private float _bounceFactor = 0.1f; // Reduced from 0.5
    [SerializeField] private float _dampingFactor = 0.98f; // Adjust as needed
    [SerializeField] private bool _addEdgeCollider = false;

    [Header("Constraints")]
    [SerializeField] private int _numOfConstraintRuns = 50;

    [Header("Optimizations")]
    public int _collisionSegmentInterval = 2;

    private LineRenderer _lineRenderer;
    private List<RopeSegment> _ropeSegments = new List<RopeSegment>();

    private Vector3 _ropeStartPoint;

    private EdgeCollider2D _edgeCollider;

    private List<GameObject> _beadObjects = new List<GameObject>();

    private void Awake()
    {
        _lineRenderer = GetComponent<LineRenderer>();
        _lineRenderer.positionCount = _numOfRopeSegments;

        _ropeStartPoint = transform.position;

        for (int i = 0; i < _numOfRopeSegments; i++)
        {
            _ropeSegments.Add(new RopeSegment(_ropeStartPoint));

            //add beads
            if (_addBeads)
            {
                GameObject go = Instantiate(_beadObject, _ropeStartPoint, Quaternion.identity);
                go.transform.localScale = _beadSize;
                _beadObjects.Add(go);
            }

            _ropeStartPoint.y -= _ropeSegmentLength;
        }

        if (_addEdgeCollider)
        {
            _edgeCollider = gameObject.AddComponent<EdgeCollider2D>();
            _edgeCollider.points = new Vector2[_numOfRopeSegments];
        }
    }

    private void Update()
    {
        DrawRope();

        if (_addEdgeCollider)
            UpdateEdgeCollider();
    }

    private void FixedUpdate()
    {
        Simulate();

        for (int i = 0; i < _numOfConstraintRuns; i++)
        {
            ApplyConstraints();

            if (i % _collisionSegmentInterval == 0)
                HandleCollisions();
        }
    }

    private void DrawRope()
    {
        Vector3[] ropePositions = new Vector3[_numOfRopeSegments];
        for (int i = 0; i < _numOfRopeSegments; i++)
        {
            ropePositions[i] = _ropeSegments[i].CurrentPosition;
        }

        _lineRenderer.SetPositions(ropePositions);

        //update bead positions
        if (_addBeads)
        {
            for (int i = 0; i < _numOfRopeSegments; i++)
            {
                _beadObjects[i].transform.position = _ropeSegments[i].CurrentPosition;
            }
        }
    }

    private void UpdateEdgeCollider()
    {
        Vector2[] edgePoints = new Vector2[_numOfRopeSegments];
        for (int i = 0; i < _numOfRopeSegments; i++)
        {
            // Convert world positions to local positions for the edge collider
            edgePoints[i] = transform.InverseTransformPoint(_ropeSegments[i].CurrentPosition);
        }

        _edgeCollider.points = edgePoints;
    }

    private void Simulate()
    {
        for (int i = 0; i < _ropeSegments.Count; i++)
        {
            Vector2 velocity = (_ropeSegments[i].CurrentPosition - _ropeSegments[i].OldPosition) * _dampingFactor;
            RopeSegment segment = _ropeSegments[i];

            segment.OldPosition = segment.CurrentPosition;
            segment.CurrentPosition += velocity;
            segment.CurrentPosition += _gravityForce * Time.fixedDeltaTime;
            _ropeSegments[i] = segment;
        }
    }

    private void ApplyConstraints()
    {
        // Keep first point attached to mouse
        RopeSegment firstSegment = _ropeSegments[0];
        firstSegment.CurrentPosition = transform.position;
        _ropeSegments[0] = firstSegment;

        for (int i = 0; i < _numOfRopeSegments - 1; i++)
        {
            RopeSegment currentSeg = _ropeSegments[i];
            RopeSegment nextSeg = _ropeSegments[i + 1];

            // Get the current distance between rope segments
            float dist = (currentSeg.CurrentPosition - nextSeg.CurrentPosition).magnitude;
            float difference = (dist - _ropeSegmentLength);
            Vector2 changeDir = (currentSeg.CurrentPosition - nextSeg.CurrentPosition).normalized;
            Vector2 changeVector = changeDir * difference;

            if (i != 0)
            {
                currentSeg.CurrentPosition -= (changeVector * 0.5f);
                nextSeg.CurrentPosition += (changeVector * 0.5f);
            }
            else
            {
                nextSeg.CurrentPosition += changeVector;
            }

            _ropeSegments[i] = currentSeg;
            _ropeSegments[i + 1] = nextSeg;
        }
    }

    private void HandleCollisions()
    {
        // Skip the first segment (attached to the mouse)
        for (int i = 1; i < _ropeSegments.Count; i++)
        {
            RopeSegment segment = _ropeSegments[i];
            Vector2 velocity = segment.CurrentPosition - segment.OldPosition;
            Collider2D[] colliders = Physics2D.OverlapCircleAll(segment.CurrentPosition, _collisionRadius, _collisionMask);

            // Process each collider individually
            foreach (Collider2D collider in colliders)
            {
                Vector2 closestPoint = collider.ClosestPoint(segment.CurrentPosition);
                float distance = Vector2.Distance(segment.CurrentPosition, closestPoint);

                // If within the collision radius, resolve the penetration
                if (distance < _collisionRadius)
                {
                    Vector2 normal = (segment.CurrentPosition - closestPoint).normalized;
                    if (normal == Vector2.zero)
                    {
                        // Fallback: use the direction from the collider's center
                        normal = (segment.CurrentPosition - (Vector2)collider.transform.position).normalized;
                    }

                    float penetration = _collisionRadius - distance;
                    // Clamp correction to avoid large jumps
                    float correction = Mathf.Min(penetration, 0.05f);
                    segment.CurrentPosition += normal * correction;

                    // Reflect velocity with bounce factor
                    velocity = Vector2.Reflect(velocity, normal) * _bounceFactor;
                }
            }

            segment.OldPosition = segment.CurrentPosition - velocity;
            _ropeSegments[i] = segment;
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


