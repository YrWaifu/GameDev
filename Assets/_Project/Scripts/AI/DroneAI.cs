using UnityEngine;
using UnityEngine.AI;

namespace StealthGame
{
    public enum DroneState { Patrol, Suspicious, Alert, Stunned }

    [RequireComponent(typeof(NavMeshAgent))]
    public class DroneAI : MonoBehaviour, INoiseListener
    {
        [Header("Path")]
        public DronePatrolPath patrolPath;

        [Header("Speeds")]
        public float patrolSpeed = 3f;
        public float suspiciousSpeed = 3.5f;
        public float alertSpeed = 6f;

        [Header("Detection")]
        public float baseHearingRange = 26f;
        public float darkHearingRange = 14f;
        public float alertDecayRate = 5f;
        public float alertFromNoiseScale = 2.8f;
        public float searchDuration = 4f;
        public float catchDistance = 1.8f;

        [Header("Thresholds")]
        public float suspiciousThreshold = 40f;
        public float alertThreshold = 70f;

        [Header("Visual")]
        public Renderer bodyRenderer;
        public Color patrolColor = new Color(0.66f, 0.13f, 0.13f);
        public Color suspiciousColor = new Color(1f, 0.75f, 0.15f);
        public Color alertColor = new Color(1f, 0.1f, 0.1f);
        public Color stunnedColor = new Color(0.3f, 0.3f, 0.8f);

        [Header("Audio")]
        public AudioSource droneAudio;

        public DroneState State { get; private set; } = DroneState.Patrol;
        public float Alert { get; private set; }
        public float HearingRange { get; private set; }

        private NavMeshAgent agent;
        private int waypointIndex;
        private Vector3 lastKnownNoisePos;
        private bool hasInvestigationTarget;
        private float searchTimer;
        private float stunTimer;
        private bool playedAlertTone;

        private Vector3 decoyLockPos;
        private float decoyLockTimer;
        private float throwDecoyFocusTimer;

        private Transform player;
        private MaterialPropertyBlock mpb;

        private void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            HearingRange = baseHearingRange;
            mpb = new MaterialPropertyBlock();
        }

        private void OnEnable()
        {
            if (NoiseSystem.Instance != null) NoiseSystem.Instance.Register(this);
        }

        private void OnDisable()
        {
            if (NoiseSystem.Instance != null) NoiseSystem.Instance.Unregister(this);
        }

        private void Start()
        {
            if (NoiseSystem.Instance != null) NoiseSystem.Instance.Register(this);

            var p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) player = p.transform;
        }

        private void Update()
        {
            UpdateHearingRange();
            if (throwDecoyFocusTimer > 0f) throwDecoyFocusTimer -= Time.deltaTime;

            UpdateDecoyLock();
            if (IsDecoyed)
            {
                UpdateVisual();
                return;
            }

            UpdateState();
            DecayAlert();
            UpdateVisual();
            CheckCatchPlayer();
        }

        public bool IsDecoyed => decoyLockTimer > 0f && State != DroneState.Stunned;

        public void ForceInvestigate(Vector3 pos, float lockDuration)
        {
            if (State == DroneState.Stunned) return;
            decoyLockPos = pos;
            decoyLockTimer = Mathf.Max(decoyLockTimer, lockDuration);
            Alert = 0f;
        }

        private void UpdateDecoyLock()
        {
            if (decoyLockTimer <= 0f) return;
            decoyLockTimer -= Time.deltaTime;
            if (State == DroneState.Stunned) return;

            Alert = 0f;
            hasInvestigationTarget = false;
            searchTimer = 0f;
            State = DroneState.Alert;
            if (agent != null)
            {
                agent.speed = alertSpeed;
                agent.isStopped = false;
                if (agent.isOnNavMesh) agent.SetDestination(decoyLockPos);
            }
        }

        private void UpdateHearingRange()
        {
            HearingRange = Mathf.Lerp(darkHearingRange, baseHearingRange, Mathf.Clamp01(NoiseSystem.GlobalLightLevel));
        }

        private void DecayAlert()
        {
            if (State == DroneState.Stunned) return;
            Alert = Mathf.Max(0f, Alert - alertDecayRate * Time.deltaTime);
        }

        private void UpdateState()
        {
            if (State == DroneState.Stunned)
            {
                stunTimer -= Time.deltaTime;
                if (stunTimer <= 0f)
                {
                    SetState(DroneState.Patrol);
                    agent.isStopped = false;
                }
                return;
            }

            if (Alert >= alertThreshold) SetState(DroneState.Alert);
            else if (Alert >= suspiciousThreshold) SetState(DroneState.Suspicious);
            else SetState(DroneState.Patrol);

            switch (State)
            {
                case DroneState.Patrol: TickPatrol(); break;
                case DroneState.Suspicious: TickSuspicious(); break;
                case DroneState.Alert: TickAlert(); break;
            }
        }

        private void SetState(DroneState newState)
        {
            if (State == newState) return;
            State = newState;

            switch (newState)
            {
                case DroneState.Patrol:
                    agent.speed = patrolSpeed;
                    hasInvestigationTarget = false;
                    searchTimer = 0f;
                    playedAlertTone = false;
                    break;
                case DroneState.Suspicious:
                    agent.speed = suspiciousSpeed;
                    break;
                case DroneState.Alert:
                    agent.speed = alertSpeed;
                    if (!playedAlertTone && GameSounds.Instance != null)
                    {
                        GameSounds.Instance.Play2D(GameSounds.Instance.alertRisingClip, 0.7f);
                        playedAlertTone = true;
                    }
                    break;
            }
        }

        private void TickPatrol()
        {
            if (patrolPath == null || patrolPath.Count == 0) return;
            if (!agent.pathPending && agent.remainingDistance < 0.5f)
            {
                waypointIndex = (waypointIndex + 1) % patrolPath.Count;
                agent.SetDestination(patrolPath.GetWaypoint(waypointIndex));
            }
            else if (!agent.hasPath)
            {
                agent.SetDestination(patrolPath.GetWaypoint(waypointIndex));
            }
        }

        private void TickSuspicious()
        {
            if (!hasInvestigationTarget) return;
            agent.SetDestination(lastKnownNoisePos);
            if (!agent.pathPending && agent.remainingDistance < 0.8f)
            {
                searchTimer += Time.deltaTime;
                if (searchTimer > searchDuration)
                {
                    searchTimer = 0f;
                    hasInvestigationTarget = false;
                    Alert = Mathf.Max(0f, Alert - 20f);
                }
            }
        }

        private void TickAlert()
        {
            if (hasInvestigationTarget)
            {
                agent.SetDestination(lastKnownNoisePos);
                if (!agent.pathPending && agent.remainingDistance < 0.8f)
                {
                    searchTimer += Time.deltaTime;
                    if (searchTimer > searchDuration)
                    {
                        searchTimer = 0f;
                        hasInvestigationTarget = false;
                        Alert = suspiciousThreshold - 5f;
                    }
                }
            }
        }

        private void CheckCatchPlayer()
        {
            if (player == null || State != DroneState.Alert) return;
            if (Vector3.Distance(transform.position, player.position) <= catchDistance)
            {
                if (GameManager.Instance != null) GameManager.Instance.OnGameOver();
            }
        }

        public void OnHearNoise(SoundEvent ev, float perceivedIntensity)
        {
            if (State == DroneState.Stunned) return;
            if (IsDecoyed) return;

            if (ev.isDecoy)
            {
                Alert = Mathf.Min(Alert, suspiciousThreshold + 10f);
                lastKnownNoisePos = ev.position;
                hasInvestigationTarget = true;
                searchTimer = 0f;
                throwDecoyFocusTimer = 4f;
                return;
            }

            if (throwDecoyFocusTimer > 0f) return;

            float add = perceivedIntensity * alertFromNoiseScale;
            Alert = Mathf.Min(100f, Alert + add);

            lastKnownNoisePos = ev.position;
            hasInvestigationTarget = true;
            searchTimer = 0f;
        }

        public Vector3 GetListenerPosition() => transform.position + Vector3.up * 0.5f;
        public float GetHearingRange() => HearingRange;

        public void Stun(float duration)
        {
            SetState(DroneState.Stunned);
            stunTimer = duration;
            Alert = 0f;
            agent.isStopped = true;
        }

        private void UpdateVisual()
        {
            if (bodyRenderer == null) return;
            Color c = patrolColor;
            switch (State)
            {
                case DroneState.Suspicious: c = suspiciousColor; break;
                case DroneState.Alert: c = alertColor; break;
                case DroneState.Stunned: c = stunnedColor; break;
            }
            bodyRenderer.GetPropertyBlock(mpb);
            mpb.SetColor("_Color", c);
            mpb.SetColor("_BaseColor", c);
            mpb.SetColor("_EmissionColor", c * 0.6f);
            bodyRenderer.SetPropertyBlock(mpb);
        }
    }
}
