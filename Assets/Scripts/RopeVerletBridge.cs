using UnityEngine;
using System.Collections.Generic;
using UnityEngine.InputSystem;

[RequireComponent(typeof(LineRenderer))]
public class RopeVerletBridge : MonoBehaviour
{
    [Header("Rope")]
    [SerializeField] private int _numOfRopeSegments = 35;
    [SerializeField] private float _ropeSegmentLength = 0.25f;

    [Header("Physics")]
    [SerializeField] private Vector2 _gravityForce = new Vector2(0f, -2f);
    [SerializeField] private float _dampingFactor = 0.98f; 
    [SerializeField] private bool _addEdgeCollider = false;
    [SerializeField] private float _edgeColliderRadius = 0.1f;

    [Header("Constraints")]
    [SerializeField] private int _numOfConstraintRuns = 50;

    [Header("Bridge")]
    public Transform StartTrans;
    public Transform EndTrans;

    [Header("Elastic")]
    [SerializeField] private float _pullStrength = 25f;
    [SerializeField] private float _maxPullDistance = 15f;

    private LineRenderer _lineRenderer;
    private List<RopeSegment> _ropeSegments = new List<RopeSegment>();

    private Vector3 _ropeStartPoint;

    private EdgeCollider2D _edgeCollider;

    private int _grabbedSegmentIndex = -1;
    private bool _mouseWasPressed;

    private void Awake()
    {
        _lineRenderer = GetComponent<LineRenderer>();
        _lineRenderer.positionCount = _numOfRopeSegments;

        _ropeStartPoint = StartTrans.position;

        for (int i = 0; i < _numOfRopeSegments; i++)
        {
            _ropeSegments.Add(new RopeSegment(_ropeStartPoint));
            _ropeStartPoint.y -= _ropeSegmentLength;
        }

        if (_addEdgeCollider)
        {
            _edgeCollider = gameObject.AddComponent<EdgeCollider2D>();
            _edgeCollider.edgeRadius = _edgeColliderRadius;
            _edgeCollider.points = new Vector2[_numOfRopeSegments];
        }
    }

    private void Update()
    {
        DrawRope();

        if (_addEdgeCollider)
            UpdateEdgeCollider();
    }

    private void CheckForMouse()
    {
        if (Mouse.current.leftButton.isPressed)
        {
            Vector2 worldPos = Camera.main.ScreenToWorldPoint(Mouse.current.position.ReadValue());

            if (_grabbedSegmentIndex == -1)
            {
                //find the closest segment to the mouse
                float closestDistance = Mathf.Infinity;
                for (int i = 1; i < _numOfRopeSegments -1; i++)
                {
                    float distance = Vector2.Distance(_ropeSegments[i].CurrentPosition, worldPos);
                    if (distance < closestDistance)
                    {
                        closestDistance = distance;
                        _grabbedSegmentIndex = i;
                    }
                }
            }

            if (_grabbedSegmentIndex != -1)
            {
                // Instead of directly setting position, apply a force toward mouse
                RopeSegment segment = _ropeSegments[_grabbedSegmentIndex];

                // Calculate direction and distance to mouse
                Vector2 toMouse = worldPos - segment.CurrentPosition;

                // Apply a force proportional to distance but with a maximum limit
                float pullDistance = Mathf.Min(toMouse.magnitude, _maxPullDistance);
                Vector2 pullForce = toMouse.normalized * pullDistance * _pullStrength * Time.deltaTime;

                // Apply the pull force to the segment
                segment.CurrentPosition += pullForce;
                _ropeSegments[_grabbedSegmentIndex] = segment;
            }
        }

        else
        {
            _grabbedSegmentIndex = -1;
        }

    }


    private void FixedUpdate()
    {
        CheckForMouse();
        Simulate();

        for (int i = 0; i < _numOfConstraintRuns; i++)
        {
            ApplyConstraints();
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
        // Fix the first and last points
        RopeSegment firstSegment = _ropeSegments[0];
        firstSegment.CurrentPosition = StartTrans.position;
        _ropeSegments[0] = firstSegment;

        RopeSegment lastSegment = _ropeSegments[_ropeSegments.Count - 1];
        lastSegment.CurrentPosition = EndTrans.position;
        _ropeSegments[_ropeSegments.Count - 1] = lastSegment;

        // Apply distance constraints for all segments
        for (int i = 0; i < _numOfRopeSegments - 1; i++)
        {
            RopeSegment firstSeg = _ropeSegments[i];
            RopeSegment secondSeg = _ropeSegments[i + 1];

            float dist = (firstSeg.CurrentPosition - secondSeg.CurrentPosition).magnitude;
            float error = Mathf.Abs(dist - _ropeSegmentLength);
            Vector2 changeDir = Vector2.zero;

            if (dist > _ropeSegmentLength) //pull segments together when they're too far apart
            {
                changeDir = (firstSeg.CurrentPosition - secondSeg.CurrentPosition).normalized;
            }
            else if (dist < _ropeSegmentLength) //push segments apart when they're too close.
            {
                changeDir = (secondSeg.CurrentPosition - firstSeg.CurrentPosition).normalized;
            }

            Vector2 changeAmount = changeDir * error;

            // Don't move the fixed endpoints
            if (i == 0)
            {
                secondSeg.CurrentPosition += changeAmount;
                _ropeSegments[i + 1] = secondSeg;
            }
            else if (i == _numOfRopeSegments - 2)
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


