using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BossController : MonoBehaviour
{
    private enum BossPhase
    {
        PhaseOne
    }

    private enum AttackPattern
    {
        NormalAttack,
        Strike,
        UnderSlash,
        UnderPunch,
        LightConcentration,
        JumpStrike
    }

    private enum AttackPatternRange
    {
        Close,
        Ranged
    }

    [System.Serializable]
    private struct AttackPatternWeight
    {
        public AttackPattern pattern;
        [Min(0f)] public float baseWeight;
    }

    [Header("Phase One Pattern Weights")]
    [SerializeField] private AttackPatternWeight[] phaseOnePatternWeights =
    {
        new AttackPatternWeight { pattern = AttackPattern.NormalAttack, baseWeight = 1f },
        new AttackPatternWeight { pattern = AttackPattern.Strike, baseWeight = 1f },
        new AttackPatternWeight { pattern = AttackPattern.UnderSlash, baseWeight = 1f },
        new AttackPatternWeight { pattern = AttackPattern.UnderPunch, baseWeight = 1f },
        new AttackPatternWeight { pattern = AttackPattern.LightConcentration, baseWeight = 1f },
        new AttackPatternWeight { pattern = AttackPattern.JumpStrike, baseWeight = 1f }
    };

    private const int lightConcentrationMinStarCount = 4;
    private const int lightConcentrationMaxStarCount = 6;
    private const int lightConcentrationMinShotCount = 3;
    private const int lightConcentrationMaxShotCount = 5;
    private const float underPunchRangedFollowUpChance = 0.5f;
    private const float immediatePatternFollowUpChance = 0.2f;
    [Header("References")]
    [SerializeField] private Animator animator;
    [SerializeField] private BossAnimation bossAnimation;
    [SerializeField] private BossStat bossStat;
    [SerializeField] private Transform playerTransform;
    [SerializeField] private GameObject normalAttackEffect;
    [SerializeField] private SpriteRenderer bossSpriteRenderer;
    [SerializeField] private GameObject underSlashEffectObject;
    [SerializeField] private Sprite lightStarEffectSprite;
    [SerializeField] private GameObject jumpStrikeEffect1;
    [SerializeField] private GameObject jumpStrikeEffect2;
    [SerializeField] private Transform bossWallLeft;
    [SerializeField] private Transform bossWallRight;

    [Header("Wall Collision")]
    [SerializeField] private LayerMask wallLayer;
    [SerializeField] private float wallCheckRadius = 0.5f;
    [SerializeField] private float wallPadding = 0.02f;

    [Header("Phase One")]
    [SerializeField] private float battleStartDelay = 2f;
    [SerializeField] private float stopDistance = 3f;
    [SerializeField] private float teleportDistance = 3f;
    [SerializeField] private float moveSpeed = 2f;
    [SerializeField] private float idleAfterAttack = 1f;
    [SerializeField] private float minPatternInterval = 3f;
    [SerializeField] private float maxPatternInterval = 8f;
    [SerializeField] private float betweenPatternMoveDuration = 1.5f;
    [SerializeField] private float facePlayerInterval = 0.1f;

    [Header("Pattern Distance Weights")]
    [SerializeField, Min(0.01f)] private float patternDistanceThreshold = 5f;
    [SerializeField, Min(0f)] private float closePatternNearDistanceMultiplier = 2f;
    [SerializeField, Min(0f)] private float closePatternFarDistanceMultiplier = 0.5f;
    [SerializeField, Min(0f)] private float distantPatternNearDistanceMultiplier = 0.5f;
    [SerializeField, Min(0f)] private float distantPatternFarDistanceMultiplier = 2f;

    [Header("Normal Attack")]
    [SerializeField] private string normalAttackAnimation = "BossNormalAttack";
    [SerializeField] private float attackWindow = 0.1f;
    [SerializeField] private float attackPathRadius = 0.5f;
    [SerializeField] private float effectRadius = 1f;
    [SerializeField] private float effectForwardOffset = 1f;
    [SerializeField] private float effectFadeDuration = 0.35f;
    [SerializeField] private float normalAttackDamage = 20f;
    [SerializeField] private LayerMask playerLayer;

    [Header("Strike Attack")]
    [SerializeField] private string strikeAnimation = "BossStrike";
    [SerializeField] private float strikeRange = 3.5f;
    [SerializeField] private float strikeWidth = 3f;
    [SerializeField] private float strikeDamage = 20f;
    [SerializeField] private GameObject strikeEffectObject;
    [SerializeField] private float strikeEffectFadeDuration = 0.4f;
    [SerializeField] private float strikeCameraShakeDuration = 0.15f;
    [SerializeField] private float strikeCameraShakeMagnitude = 0.12f;

    [Header("Under Slash")]
    [SerializeField] private string underSlashAnimation = "BossUnderSlash";
    [SerializeField] private float underSlashRushDuration = 0.45f;
    [SerializeField] private float underSlashEffectFadeDuration = 0.5f;
    [SerializeField] private float underSlashHitNormalizedTime = 0.8f;
    [SerializeField] private float underSlashWallInset = 0.5f;
    [SerializeField, Min(0.01f)] private float underSlashAttackHeight = 1f;
    [SerializeField] private LayerMask groundLayer;
    [SerializeField] private float underSlashDamage = 20f;

    [Header("Under Punch")]
    [SerializeField] private string underPunchAnimation = "BossUnderPunch";
    [SerializeField, Min(0.01f)] private float underPunchDamage = 20f;
    [SerializeField, Min(0.01f)] private float underPunchRadius = 0.8f;
    [SerializeField, Min(0f)] private float underPunchKnockbackImpulse = 20f;
    [SerializeField, Min(0.01f)] private float underPunchRingDuration = 0.18f;
    [SerializeField, Min(0.01f)] private float underPunchRingStartRadius = 0.03f;
    [SerializeField, Min(0.01f)] private float underPunchRingWidth = 0.05f;

    [Header("Light Concentration")]
    [SerializeField] private string lightConcentrationAnimation = "BossLightConcentration";
    [SerializeField, Min(0f)] private float lightConcentrationStartupDelay = 1.5f;
    [SerializeField, Min(0f)] private float lightConcentrationShotInterval = 0.8f;
    [SerializeField, Min(0f)] private float lightConcentrationDamage = 10f;
    [SerializeField, Min(0f)] private float lightConcentrationTargetLookback = 0.1f;
    [SerializeField, Min(0.01f)] private float lightConcentrationBeamWidth = 0.1f;
    [SerializeField, Min(0.01f)] private float lightConcentrationBeamFadeDuration = 0.4f;
    [SerializeField, Min(0f)] private float lightConcentrationTelegraphDuration = 0.3f;
    [SerializeField, Min(0.01f)] private float lightConcentrationTelegraphRadius = 1f;
    [SerializeField, Min(0.01f)] private float lightConcentrationTelegraphWidth = 0.05f;

    [Header("Jump Strike")]
    [SerializeField] private string jumpStrikeAnimation = "BossJumpStrike";
    [SerializeField, Min(0.01f)] private float jumpStrikeHeight = 5f;
    [SerializeField, Min(0f)] private float jumpStrikeInterval = 0.5f;
    [SerializeField, Min(0f)] private float jumpStrikeDamage = 10f;
    [SerializeField, Min(0f)] private float jumpStrikeEffect2GroundOffset = 0.1f;
    [SerializeField, Min(0.01f)] private float jumpStrikeEffect2FadeDuration = 0.4f;

    private struct PlayerPositionSample
    {
        public float time;
        public Vector3 position;
    }

    private BossPhase currentPhase = BossPhase.PhaseOne;
    private Coroutine battleRoutine;
    private Coroutine strikeEffectFadeRoutine;
    private SpriteRenderer strikeEffectRenderer;
    private Color strikeEffectOriginalColor;
    private MainCameraFollow cameraFollow;
    private bool isFacingLeft;
    private bool isDead;
    private bool isCutscenePlaying;
    private bool isAttackPatternPlaying;
    private bool normalAttackEventTriggered;
    private bool isStrikePatternPlaying;
    private bool strikeEventTriggered;
    private bool isUnderSlashPatternPlaying;
    private bool underSlashEventTriggered;
    private bool isUnderPunchPatternPlaying;
    private bool underPunchEventTriggered;
    private bool isJumpStrikePatternPlaying;
    private bool jumpStrikeEventTriggered;
    private float jumpStrikeTargetX;
    private float jumpStrikeGroundY;
    private Vector3 jumpStrikeStartPosition;
    private bool shouldChooseRangedAfterUnderPunch;
    private AttackPattern lastPhaseOnePattern;
    private bool hasLastPhaseOnePattern;
    private Vector3 previousPosition;
    private float facePlayerTimer;
    private SpriteRenderer[] effectRenderers = new SpriteRenderer[0];
    private Color[] effectOriginalColors = new Color[0];
    private bool[] effectOriginalFlipX = new bool[0];
    private SpriteRenderer underSlashEffectRenderer;
    private Color underSlashEffectOriginalColor;
    private Coroutine underSlashEffectFadeRoutine;
    private GameObject underPunchRingObject;
    private LineRenderer underPunchRingRenderer;
    private Coroutine underPunchRingRoutine;
    private readonly List<GameObject> lightConcentrationVisuals = new List<GameObject>();
    private readonly List<PlayerPositionSample> playerPositionHistory = new List<PlayerPositionSample>();
    private Material lineEffectMaterial;

    private void Awake()
    {
        if (animator == null) animator = GetComponent<Animator>();
        if (bossAnimation == null) bossAnimation = GetComponent<BossAnimation>();
        if (bossStat == null) bossStat = GetComponent<BossStat>();
        if (bossSpriteRenderer == null) bossSpriteRenderer = GetComponentInChildren<SpriteRenderer>();
        cameraFollow = FindAnyObjectByType<MainCameraFollow>();
        if (playerTransform == null)
        {
            PlayerStat player = PlayerStat.FindAnyInScene();
            if (player != null) playerTransform = player.transform;
        }

        RecordPlayerPosition();

        if (wallLayer.value == 0)
            wallLayer = LayerMask.GetMask("Wall");

        if (playerLayer.value == 0)
        {
            int playerLayerIndex = LayerMask.NameToLayer("Player");
            playerLayer = playerLayerIndex >= 0 ? 1 << playerLayerIndex : ~0;
        }

        if (groundLayer.value == 0)
            groundLayer = LayerMask.GetMask("Ground");

        CacheEffectRenderers();
        CacheStrikeEffect();
        CacheUnderSlashEffect();
        previousPosition = transform.position;

        if (bossStat != null)
            bossStat.OnDeath += StopBattle;
    }

    private void Update()
    {
        RecordPlayerPosition();

        if (isDead || isCutscenePlaying || isAttackPatternPlaying || playerTransform == null)
            return;

        facePlayerTimer -= Time.deltaTime;
        if (facePlayerTimer <= 0f)
        {
            FacePlayer();
            facePlayerTimer = Mathf.Max(0.01f, facePlayerInterval);
        }
    }

    private void OnDisable()
    {
        if (battleRoutine != null)
            StopCoroutine(battleRoutine);

        isJumpStrikePatternPlaying = false;
        jumpStrikeEventTriggered = false;

        if (underPunchRingRoutine != null)
            StopCoroutine(underPunchRingRoutine);
        if (underPunchRingObject != null)
            Destroy(underPunchRingObject);
        underPunchRingObject = null;
        underPunchRingRenderer = null;
        underPunchRingRoutine = null;

        ClearLightConcentrationVisuals();
    }

    private void OnDestroy()
    {
        if (bossStat != null)
            bossStat.OnDeath -= StopBattle;

        if (lineEffectMaterial != null)
            Destroy(lineEffectMaterial);
    }

    private IEnumerator BattleRoutine()
    {
        yield return new WaitForSeconds(battleStartDelay);
        bool hasScheduledPattern = false;
        AttackPattern scheduledPattern = default;

        while (!isDead && !isCutscenePlaying)
        {
            if (playerTransform == null)
            {
                FindPlayer();
                yield return null;
                continue;
            }

            if (!hasScheduledPattern)
            {
                if (!TryChoosePhaseOnePattern(out scheduledPattern))
                {
                    Debug.LogError("No phase one attack patterns have a positive weight.", this);
                    yield return WaitBetweenPatterns();
                    continue;
                }

                hasScheduledPattern = true;
            }

            yield return ExecuteCurrentPhase(scheduledPattern);
            if (isDead || isCutscenePlaying)
                break;

            FacePlayer();
            bool chooseRangedFollowUp = scheduledPattern == AttackPattern.UnderPunch
                && shouldChooseRangedAfterUnderPunch;
            shouldChooseRangedAfterUnderPunch = false;

            bool hasRangedFollowUp = chooseRangedFollowUp &&
                TryChooseRangedPhaseOnePattern(out scheduledPattern);
            if (hasRangedFollowUp)
            {
                hasScheduledPattern = true;
            }
            else
            {
                if (chooseRangedFollowUp)
                    Debug.LogError("No ranged phase one attack patterns have a positive weight.", this);

                hasScheduledPattern = TryChoosePhaseOnePattern(out scheduledPattern);
                if (!hasScheduledPattern)
                    Debug.LogError("No phase one attack patterns have a positive weight.", this);
            }

            if (!hasScheduledPattern ||
                (!hasRangedFollowUp && Random.value >= immediatePatternFollowUpChance))
                yield return WaitBetweenPatterns();
        }
    }

    private IEnumerator WaitBetweenPatterns()
    {
        yield return new WaitForSeconds(idleAfterAttack);
        float remainingInterval = Random.Range(minPatternInterval, maxPatternInterval) - idleAfterAttack;
        remainingInterval = Mathf.Max(0f, remainingInterval);
        float moveDuration = Mathf.Min(remainingInterval, betweenPatternMoveDuration);
        yield return MoveBetweenPatterns(moveDuration);
        yield return new WaitForSeconds(remainingInterval - moveDuration);
    }

    private IEnumerator ExecuteCurrentPhase(AttackPattern pattern)
    {
        switch (currentPhase)
        {
            case BossPhase.PhaseOne:
                yield return ExecutePhaseOnePattern(pattern);
                break;
        }
    }

    private IEnumerator ExecutePhaseOnePattern(AttackPattern pattern)
    {
        shouldChooseRangedAfterUnderPunch = false;

        switch (pattern)
        {
            case AttackPattern.NormalAttack:
                yield return ExecuteNormalAttackPattern();
                break;
            case AttackPattern.Strike:
                yield return ExecuteStrikePattern();
                break;
            case AttackPattern.UnderSlash:
                yield return ExecuteUnderSlashPattern();
                break;
            case AttackPattern.UnderPunch:
                yield return ExecuteUnderPunchPattern();
                break;
            case AttackPattern.LightConcentration:
                yield return ExecuteLightConcentrationPattern();
                break;
            case AttackPattern.JumpStrike:
                yield return ExecuteJumpStrikePattern();
                break;
        }
    }

    private bool TryChoosePhaseOnePattern(out AttackPattern selectedPattern)
    {
        return TryChoosePhaseOnePattern(false, out selectedPattern);
    }

    private bool TryChooseRangedPhaseOnePattern(out AttackPattern selectedPattern)
    {
        return TryChoosePhaseOnePattern(true, out selectedPattern);
    }

    private bool TryChoosePhaseOnePattern(bool rangedOnly, out AttackPattern selectedPattern)
    {
        bool excludeLastPattern = hasLastPhaseOnePattern;
        float totalWeight = GetTotalPhaseOnePatternWeight(excludeLastPattern, rangedOnly);
        if (totalWeight <= 0f && excludeLastPattern)
        {
            excludeLastPattern = false;
            totalWeight = GetTotalPhaseOnePatternWeight(excludeLastPattern, rangedOnly);
        }

        if (totalWeight <= 0f)
        {
            selectedPattern = default;
            return false;
        }

        float randomWeight = Random.value * totalWeight;
        AttackPattern fallbackPattern = default;
        foreach (AttackPatternWeight patternWeight in phaseOnePatternWeights)
        {
            float weight = GetPhaseOnePatternWeight(patternWeight, excludeLastPattern, rangedOnly);
            if (weight <= 0f)
                continue;

            fallbackPattern = patternWeight.pattern;
            if (randomWeight < weight)
            {
                selectedPattern = patternWeight.pattern;
                lastPhaseOnePattern = selectedPattern;
                hasLastPhaseOnePattern = true;
                return true;
            }

            randomWeight -= weight;
        }

        selectedPattern = fallbackPattern;
        lastPhaseOnePattern = selectedPattern;
        hasLastPhaseOnePattern = true;
        return true;
    }

    private float GetTotalPhaseOnePatternWeight(bool excludeLastPattern, bool rangedOnly)
    {
        if (phaseOnePatternWeights == null)
            return 0f;

        float totalWeight = 0f;
        foreach (AttackPatternWeight patternWeight in phaseOnePatternWeights)
            totalWeight += GetPhaseOnePatternWeight(patternWeight, excludeLastPattern, rangedOnly);

        return totalWeight;
    }

    private float GetPhaseOnePatternWeight(
        AttackPatternWeight patternWeight,
        bool excludeLastPattern,
        bool rangedOnly)
    {
        if (excludeLastPattern && patternWeight.pattern == lastPhaseOnePattern)
            return 0f;

        if (rangedOnly && GetAttackPatternRange(patternWeight.pattern) != AttackPatternRange.Ranged)
            return 0f;

        return Mathf.Max(0f, patternWeight.baseWeight) *
            GetPhaseOnePatternContextMultiplier(patternWeight.pattern);
    }

    private float GetPhaseOnePatternContextMultiplier(AttackPattern pattern)
    {
        if (playerTransform == null)
            return 1f;

        bool playerIsNear = Mathf.Abs(playerTransform.position.x - transform.position.x)
            <= patternDistanceThreshold;
        if (GetAttackPatternRange(pattern) == AttackPatternRange.Close)
        {
            return playerIsNear
                ? closePatternNearDistanceMultiplier
                : closePatternFarDistanceMultiplier;
        }

        return playerIsNear
            ? distantPatternNearDistanceMultiplier
            : distantPatternFarDistanceMultiplier;
    }

    private AttackPatternRange GetAttackPatternRange(AttackPattern pattern)
    {
        switch (pattern)
        {
            case AttackPattern.NormalAttack:
            case AttackPattern.Strike:
            case AttackPattern.UnderPunch:
                return AttackPatternRange.Close;
            case AttackPattern.UnderSlash:
            case AttackPattern.LightConcentration:
            case AttackPattern.JumpStrike:
                return AttackPatternRange.Ranged;
            default:
                Debug.LogError($"Boss attack pattern '{pattern}' has no range classification.", this);
                return AttackPatternRange.Close;
        }
    }

    private IEnumerator ExecuteNormalAttackPattern()
    {
        yield return MoveToAttackDistance();

        if (isDead || playerTransform == null)
            yield break;

        FacePlayer();
        isAttackPatternPlaying = true;
        PlayNormalAttackAnimation();

        while (!normalAttackEventTriggered && !isDead && !isCutscenePlaying)
            yield return null;

        normalAttackEventTriggered = false;

        if (isDead || isCutscenePlaying)
        {
            isAttackPatternPlaying = false;
            yield break;
        }

        yield return ExecuteNormalAttack();
        yield return WaitForNormalAttackAnimation();
        isAttackPatternPlaying = false;
        FacePlayer();
    }

    private IEnumerator ExecuteStrikePattern()
    {
        yield return MoveToAttackDistance();

        if (isDead || isCutscenePlaying || playerTransform == null)
            yield break;

        if (animator == null || string.IsNullOrEmpty(strikeAnimation) ||
            !animator.HasState(0, Animator.StringToHash($"Base Layer.{strikeAnimation}")))
        {
            Debug.LogError($"Boss strike animation state '{strikeAnimation}' is missing.", this);
            yield break;
        }

        FacePlayer();
        isAttackPatternPlaying = true;
        isStrikePatternPlaying = true;
        strikeEventTriggered = false;
        animator.Play(strikeAnimation, 0, 0f);

        while (!isDead && !isCutscenePlaying)
        {
            AnimatorStateInfo stateInfo = animator.GetCurrentAnimatorStateInfo(0);
            if (stateInfo.IsName(strikeAnimation) && stateInfo.normalizedTime >= 1f)
                break;

            yield return null;
        }

        if (!isDead && !isCutscenePlaying)
            animator.Play("BossIdle", 0, 0f);

        isStrikePatternPlaying = false;
        isAttackPatternPlaying = false;
        FacePlayer();
    }

    private IEnumerator ExecuteUnderSlashPattern()
    {
        if (!TryGetArenaBounds(out Bounds arenaBounds))
        {
            Debug.LogError("Boss under-slash requires at least one active collider on the Ground layer.", this);
            yield break;
        }

        if (animator == null || string.IsNullOrEmpty(underSlashAnimation) ||
            !animator.HasState(0, Animator.StringToHash($"Base Layer.{underSlashAnimation}")))
        {
            Debug.LogError($"Boss under-slash animation state '{underSlashAnimation}' is missing.", this);
            yield break;
        }

        isAttackPatternPlaying = true;
        isUnderSlashPatternPlaying = true;
        underSlashEventTriggered = false;

        if (!TryGetBossWallBounds(out float wallLeftX, out float wallRightX))
        {
            Debug.LogError("Boss under-slash requires BossWallLeft and BossWallRight references.", this);
            yield break;
        }

        bool targetRightSide = Random.value < 0.5f;
        float sideInset = bossSpriteRenderer != null ? bossSpriteRenderer.bounds.extents.x : wallCheckRadius;
        float targetX = targetRightSide
            ? wallRightX - Mathf.Max(sideInset, underSlashWallInset)
            : wallLeftX + Mathf.Max(sideInset, underSlashWallInset);
        targetX = Mathf.Clamp(targetX, wallLeftX, wallRightX);

        yield return RushToUnderSlashSide(targetX);

        if (isDead || isCutscenePlaying)
        {
            isUnderSlashPatternPlaying = false;
            isAttackPatternPlaying = false;
            yield break;
        }

        if (!TryGetGroundY(targetX, arenaBounds, out float groundY))
        {
            Debug.LogError("Could not find the ground below the boss for the under-slash pattern.", this);
            isUnderSlashPatternPlaying = false;
            isAttackPatternPlaying = false;
            yield break;
        }

        LandOnGround(targetX, groundY);
        isFacingLeft = targetRightSide;
        ApplyFacingDirection();
        animator.Play(underSlashAnimation, 0, 0f);

        while (!isDead && !isCutscenePlaying)
        {
            AnimatorStateInfo stateInfo = animator.GetCurrentAnimatorStateInfo(0);
            if (stateInfo.IsName(underSlashAnimation))
            {
                if (!underSlashEventTriggered &&
                    stateInfo.normalizedTime >= underSlashHitNormalizedTime)
                {
                    BossUnderSlashHit();
                }

                if (stateInfo.normalizedTime >= 1f)
                    break;
            }

            yield return null;
        }

        if (!isDead && !isCutscenePlaying)
            animator.Play("BossIdle", 0, 0f);

        isUnderSlashPatternPlaying = false;
        isAttackPatternPlaying = false;
        FacePlayer();
    }

    private IEnumerator ExecuteLightConcentrationPattern()
    {
        if (playerTransform == null)
        {
            Debug.LogError("Light concentration requires a player reference.", this);
            yield break;
        }

        if (lightStarEffectSprite == null)
        {
            Debug.LogError("Light concentration requires the LightStarEffect sprite.", this);
            yield break;
        }

        if (animator == null || string.IsNullOrEmpty(lightConcentrationAnimation) ||
            !animator.HasState(0, Animator.StringToHash($"Base Layer.{lightConcentrationAnimation}")))
        {
            Debug.LogError($"Light concentration animation state '{lightConcentrationAnimation}' is missing.", this);
            yield break;
        }

        if (!TryGetLineEffectMaterial())
            yield break;

        FacePlayer();
        isAttackPatternPlaying = true;
        animator.Play(lightConcentrationAnimation, 0, 0f);

        List<Transform> stars = new List<Transform>();
        int starCount = Random.Range(lightConcentrationMinStarCount, lightConcentrationMaxStarCount + 1);
        for (int i = 0; i < starCount; i++)
        {
            GameObject star = new GameObject("LightStarEffect");
            star.transform.position = new Vector3(
                Random.Range(18f, 40f),
                Random.Range(2.5f, 6f),
                transform.position.z);

            SpriteRenderer starRenderer = star.AddComponent<SpriteRenderer>();
            starRenderer.sprite = lightStarEffectSprite;
            if (bossSpriteRenderer != null)
            {
                starRenderer.sortingLayerID = bossSpriteRenderer.sortingLayerID;
                starRenderer.sortingOrder = bossSpriteRenderer.sortingOrder + 1;
            }

            stars.Add(star.transform);
            lightConcentrationVisuals.Add(star);
        }

        yield return new WaitForSeconds(lightConcentrationStartupDelay);

        int shotCount = Random.Range(lightConcentrationMinShotCount, lightConcentrationMaxShotCount + 1);
        for (int shot = 0; shot < shotCount; shot++)
        {
            if (isDead || isCutscenePlaying || playerTransform == null)
                break;

            List<LineRenderer> warningRings = new List<LineRenderer>();
            foreach (Transform star in stars)
            {
                if (star == null)
                    continue;

                LineRenderer warningRing = CreateLightConcentrationWarningRing(star.position);
                if (warningRing != null)
                    warningRings.Add(warningRing);
            }

            yield return AnimateLightConcentrationWarningRings(warningRings);
            if (isDead || isCutscenePlaying || playerTransform == null)
                break;

            Vector3 targetPosition = GetPlayerPositionAt(Time.time - lightConcentrationTargetLookback);
            HashSet<IDamageable> damagedTargets = new HashSet<IDamageable>();
            foreach (Transform star in stars)
            {
                if (star == null)
                    continue;

                LineRenderer beam = CreateLightConcentrationBeam(star.position, targetPosition);
                if (beam == null)
                    continue;

                StartCoroutine(FadeLightConcentrationBeam(beam));
                DamageTargetsAlongLightConcentrationBeam(
                    star.position,
                    targetPosition,
                    damagedTargets);
            }

            if (shot < shotCount - 1)
            {
                float warningDuration = Mathf.Max(0f, lightConcentrationTelegraphDuration);
                float delayBeforeNextWarning = Mathf.Max(0f, lightConcentrationShotInterval - warningDuration);
                yield return new WaitForSeconds(delayBeforeNextWarning);
            }
        }

        if (!isDead && !isCutscenePlaying)
            yield return new WaitForSeconds(Mathf.Max(0.01f, lightConcentrationBeamFadeDuration));

        ClearLightConcentrationVisuals();
        isAttackPatternPlaying = false;
        if (!isDead && !isCutscenePlaying)
        {
            animator.Play("BossIdle", 0, 0f);
            FacePlayer();
        }
    }

    private IEnumerator ExecuteUnderPunchPattern()
    {
        if (animator == null || string.IsNullOrEmpty(underPunchAnimation) ||
            !animator.HasState(0, Animator.StringToHash($"Base Layer.{underPunchAnimation}")))
        {
            Debug.LogError($"Boss under-punch animation state '{underPunchAnimation}' is missing.", this);
            yield break;
        }

        yield return MoveToAttackDistance();

        if (isDead || isCutscenePlaying || playerTransform == null)
            yield break;

        FacePlayer();
        isAttackPatternPlaying = true;
        isUnderPunchPatternPlaying = true;
        underPunchEventTriggered = false;
        animator.Play(underPunchAnimation, 0, 0f);

        while (!isDead && !isCutscenePlaying)
        {
            AnimatorStateInfo stateInfo = animator.GetCurrentAnimatorStateInfo(0);
            if (stateInfo.IsName(underPunchAnimation) && stateInfo.normalizedTime >= 1f)
                break;

            yield return null;
        }

        if (!isDead && !isCutscenePlaying)
            animator.Play("BossIdle", 0, 0f);

        isUnderPunchPatternPlaying = false;
        isAttackPatternPlaying = false;
        FacePlayer();

        shouldChooseRangedAfterUnderPunch = !isDead && !isCutscenePlaying &&
            Random.value < underPunchRangedFollowUpChance;
    }

    private IEnumerator ExecuteJumpStrikePattern()
    {
        if (playerTransform == null)
        {
            Debug.LogError("Jump strike requires a player reference.", this);
            yield break;
        }

        if (animator == null || string.IsNullOrEmpty(jumpStrikeAnimation) ||
            !animator.HasState(0, Animator.StringToHash($"Base Layer.{jumpStrikeAnimation}")))
        {
            Debug.LogError($"Boss jump-strike animation state '{jumpStrikeAnimation}' is missing.", this);
            yield break;
        }

        if (!TryGetArenaBounds(out Bounds arenaBounds))
        {
            Debug.LogError("Boss jump strike requires an active collider on the Ground layer.", this);
            yield break;
        }

        isAttackPatternPlaying = true;
        isJumpStrikePatternPlaying = true;
        int strikeCount = Random.Range(3, 6);

        for (int strike = 0; strike < strikeCount; strike++)
        {
            if (isDead || isCutscenePlaying || playerTransform == null)
                break;

            Vector3 targetPosition = playerTransform.position;
            if (!TryGetGroundY(targetPosition.x, arenaBounds, out jumpStrikeGroundY))
            {
                Debug.LogError("Could not find the ground below the jump-strike target.", this);
                break;
            }

            jumpStrikeTargetX = targetPosition.x;
            jumpStrikeStartPosition = new Vector3(
                jumpStrikeTargetX,
                targetPosition.y + jumpStrikeHeight,
                transform.position.z);

            isFacingLeft = jumpStrikeTargetX < transform.position.x;
            ApplyFacingDirection();
            transform.position = jumpStrikeStartPosition;
            previousPosition = transform.position;
            jumpStrikeEventTriggered = false;
            animator.Play(jumpStrikeAnimation, 0, 0f);

            while (!jumpStrikeEventTriggered && !isDead && !isCutscenePlaying)
                yield return null;

            if (isDead || isCutscenePlaying)
                break;

            while (!isDead && !isCutscenePlaying)
            {
                AnimatorStateInfo stateInfo = animator.GetCurrentAnimatorStateInfo(0);
                if (stateInfo.IsName(jumpStrikeAnimation) && stateInfo.normalizedTime >= 1f)
                    break;

                yield return null;
            }

            if (isDead || isCutscenePlaying)
                break;

            if (strike < strikeCount - 1)
                yield return new WaitForSeconds(jumpStrikeInterval);
        }

        isJumpStrikePatternPlaying = false;
        isAttackPatternPlaying = false;

        if (!isDead && !isCutscenePlaying)
        {
            animator.Play("BossIdle", 0, 0f);
            FacePlayer();
        }
    }

    private void RecordPlayerPosition()
    {
        if (playerTransform == null)
            return;

        float sampleTime = Time.time;
        Vector3 position = playerTransform.position;
        if (playerPositionHistory.Count > 0 &&
            playerPositionHistory[playerPositionHistory.Count - 1].time == sampleTime)
        {
            PlayerPositionSample latest = playerPositionHistory[playerPositionHistory.Count - 1];
            latest.position = position;
            playerPositionHistory[playerPositionHistory.Count - 1] = latest;
        }
        else
        {
            playerPositionHistory.Add(new PlayerPositionSample
            {
                time = sampleTime,
                position = position
            });
        }

        float oldestRequiredTime = sampleTime - lightConcentrationTargetLookback;
        while (playerPositionHistory.Count > 2 &&
               playerPositionHistory[1].time < oldestRequiredTime)
        {
            playerPositionHistory.RemoveAt(0);
        }
    }

    private Vector3 GetPlayerPositionAt(float targetTime)
    {
        if (playerPositionHistory.Count == 0)
            return playerTransform.position;

        if (targetTime <= playerPositionHistory[0].time)
            return playerPositionHistory[0].position;

        for (int i = 1; i < playerPositionHistory.Count; i++)
        {
            PlayerPositionSample next = playerPositionHistory[i];
            if (next.time < targetTime)
                continue;

            PlayerPositionSample previous = playerPositionHistory[i - 1];
            float sampleDuration = next.time - previous.time;
            if (sampleDuration <= 0f)
                return next.position;

            float interpolation = (targetTime - previous.time) / sampleDuration;
            return Vector3.Lerp(previous.position, next.position, interpolation);
        }

        return playerPositionHistory[playerPositionHistory.Count - 1].position;
    }

    private bool TryGetLineEffectMaterial()
    {
        if (lineEffectMaterial != null)
            return true;

        Shader shader = Shader.Find("Sprites/Default");
        if (shader == null)
        {
            Debug.LogError("Could not find the Sprites/Default shader for line effects.", this);
            return false;
        }

        lineEffectMaterial = new Material(shader);
        return true;
    }

    private LineRenderer CreateLightConcentrationBeam(Vector3 start, Vector3 end)
    {
        GameObject beamObject = new GameObject("LightConcentrationBeam");
        LineRenderer beam = beamObject.AddComponent<LineRenderer>();
        beam.useWorldSpace = true;
        beam.positionCount = 2;
        beam.startWidth = lightConcentrationBeamWidth;
        beam.endWidth = lightConcentrationBeamWidth;
        beam.startColor = Color.yellow;
        beam.endColor = Color.yellow;
        beam.sharedMaterial = lineEffectMaterial;
        if (bossSpriteRenderer != null)
        {
            beam.sortingLayerID = bossSpriteRenderer.sortingLayerID;
            beam.sortingOrder = bossSpriteRenderer.sortingOrder + 2;
        }

        beam.SetPosition(0, start);
        beam.SetPosition(1, end);
        lightConcentrationVisuals.Add(beamObject);
        return beam;
    }

    private IEnumerator FadeLightConcentrationBeam(LineRenderer beam)
    {
        Color originalColor = Color.yellow;
        float duration = Mathf.Max(0.01f, lightConcentrationBeamFadeDuration);
        float elapsed = 0f;
        while (elapsed < duration && beam != null)
        {
            Color color = originalColor;
            color.a *= 1f - elapsed / duration;
            beam.startColor = color;
            beam.endColor = color;
            elapsed += Time.deltaTime;
            yield return null;
        }

        if (beam != null)
        {
            lightConcentrationVisuals.Remove(beam.gameObject);
            Destroy(beam.gameObject);
        }
    }

    private LineRenderer CreateLightConcentrationWarningRing(Vector3 center)
    {
        GameObject ringObject = new GameObject("LightConcentrationWarning");
        ringObject.transform.position = center;
        LineRenderer ring = ringObject.AddComponent<LineRenderer>();
        ring.useWorldSpace = true;
        ring.loop = true;
        ring.positionCount = 32;
        ring.startWidth = lightConcentrationTelegraphWidth;
        ring.endWidth = lightConcentrationTelegraphWidth;
        ring.startColor = Color.yellow;
        ring.endColor = Color.yellow;
        ring.sharedMaterial = lineEffectMaterial;
        if (bossSpriteRenderer != null)
        {
            ring.sortingLayerID = bossSpriteRenderer.sortingLayerID;
            ring.sortingOrder = bossSpriteRenderer.sortingOrder + 2;
        }

        SetLightConcentrationWarningRingRadius(ring, center, lightConcentrationTelegraphRadius);
        lightConcentrationVisuals.Add(ringObject);
        return ring;
    }

    private IEnumerator AnimateLightConcentrationWarningRings(List<LineRenderer> warningRings)
    {
        float duration = Mathf.Max(0f, lightConcentrationTelegraphDuration);
        float elapsed = 0f;
        while (elapsed < duration)
        {
            float progress = elapsed / duration;
            float radius = Mathf.Lerp(lightConcentrationTelegraphRadius, 0f, progress);
            Color color = Color.yellow;
            color.a = 1f - progress;

            foreach (LineRenderer ring in warningRings)
            {
                if (ring == null)
                    continue;

                SetLightConcentrationWarningRingRadius(ring, ring.transform.position, radius);
                ring.startColor = color;
                ring.endColor = color;
            }

            elapsed += Time.deltaTime;
            yield return null;
        }

        foreach (LineRenderer ring in warningRings)
        {
            if (ring == null)
                continue;

            lightConcentrationVisuals.Remove(ring.gameObject);
            Destroy(ring.gameObject);
        }
    }

    private static void SetLightConcentrationWarningRingRadius(LineRenderer ring, Vector3 center, float radius)
    {
        const int segmentCount = 32;
        for (int i = 0; i < segmentCount; i++)
        {
            float angle = 2f * Mathf.PI * i / segmentCount;
            ring.SetPosition(i, center + new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * radius);
        }
    }

    private void DamageTargetsAlongLightConcentrationBeam(
        Vector2 start,
        Vector2 end,
        HashSet<IDamageable> damagedTargets)
    {
        Vector2 direction = end - start;
        float distance = direction.magnitude;
        RaycastHit2D[] hits = Physics2D.CircleCastAll(
            start,
            Mathf.Max(0.01f, lightConcentrationBeamWidth * 0.5f),
            distance > 0f ? direction / distance : Vector2.right,
            distance,
            playerLayer);

        foreach (RaycastHit2D hit in hits)
        {
            if (hit.collider != null)
                ApplyDamage(hit.collider, damagedTargets, lightConcentrationDamage);
        }
    }

    private void ClearLightConcentrationVisuals()
    {
        foreach (GameObject visual in lightConcentrationVisuals)
        {
            if (visual != null)
                Destroy(visual);
        }

        lightConcentrationVisuals.Clear();
    }

    private IEnumerator RushToUnderSlashSide(float targetX)
    {
        Vector3 startPosition = transform.position;
        float duration = Mathf.Max(0.01f, underSlashRushDuration);
        float elapsed = 0f;
        float nextAfterimageTime = 0f;
        bool isMovingLeft = targetX < startPosition.x;

        while (elapsed < duration && !isDead && !isCutscenePlaying)
        {
            elapsed += Time.deltaTime;
            float progress = Mathf.Clamp01(elapsed / duration);
            progress = progress * progress * (3f - 2f * progress);
            Vector3 position = Vector3.Lerp(startPosition, new Vector3(targetX, startPosition.y, startPosition.z), progress);
            transform.position = position;
            isFacingLeft = isMovingLeft;
            ApplyFacingDirection();

            if (elapsed >= nextAfterimageTime)
            {
                SpawnUnderSlashAfterimage();
                nextAfterimageTime = elapsed + 0.04f;
            }

            yield return null;
        }

        if (!isDead && !isCutscenePlaying)
            transform.position = new Vector3(targetX, startPosition.y, startPosition.z);
    }

    private bool TryGetArenaBounds(out Bounds arenaBounds)
    {
        Collider2D[] colliders = FindObjectsByType<Collider2D>();
        bool foundGround = false;
        arenaBounds = default;

        foreach (Collider2D groundCollider in colliders)
        {
            if (groundCollider == null || !groundCollider.enabled ||
                (groundLayer.value & (1 << groundCollider.gameObject.layer)) == 0)
                continue;

            if (!foundGround)
            {
                arenaBounds = groundCollider.bounds;
                foundGround = true;
            }
            else
            {
                arenaBounds.Encapsulate(groundCollider.bounds);
            }
        }

        return foundGround;
    }

    private bool TryGetBossWallBounds(out float wallLeftX, out float wallRightX)
    {
        wallLeftX = 0f;
        wallRightX = 0f;
        if (bossWallLeft == null || bossWallRight == null)
            return false;

        wallLeftX = Mathf.Min(bossWallLeft.position.x, bossWallRight.position.x);
        wallRightX = Mathf.Max(bossWallLeft.position.x, bossWallRight.position.x);
        return wallRightX > wallLeftX;
    }

    private bool TryGetGroundY(float x, Bounds arenaBounds, out float groundY)
    {
        Vector2 rayOrigin = new Vector2(x, arenaBounds.max.y + 10f);
        RaycastHit2D hit = Physics2D.Raycast(rayOrigin, Vector2.down,
            arenaBounds.size.y + 20f, groundLayer);
        if (hit.collider == null)
        {
            groundY = 0f;
            return false;
        }

        groundY = hit.point.y;
        return true;
    }

    private void LandOnGround(float x, float groundY)
    {
        float feetOffset = bossSpriteRenderer != null
            ? bossSpriteRenderer.bounds.min.y - transform.position.y
            : 0f;
        transform.position = new Vector3(x, groundY - feetOffset, transform.position.z);
        previousPosition = transform.position;
    }

    private void SpawnUnderSlashAfterimage()
    {
        if (bossSpriteRenderer == null || bossSpriteRenderer.sprite == null)
            return;

        GameObject afterimage = new GameObject("BossUnderSlashAfterimage");
        afterimage.transform.SetPositionAndRotation(bossSpriteRenderer.transform.position,
            bossSpriteRenderer.transform.rotation);
        afterimage.transform.localScale = bossSpriteRenderer.transform.lossyScale;

        SpriteRenderer afterimageRenderer = afterimage.AddComponent<SpriteRenderer>();
        afterimageRenderer.sprite = bossSpriteRenderer.sprite;
        afterimageRenderer.flipX = bossSpriteRenderer.flipX;
        afterimageRenderer.sortingLayerID = bossSpriteRenderer.sortingLayerID;
        afterimageRenderer.sortingOrder = bossSpriteRenderer.sortingOrder - 1;
        Color color = bossSpriteRenderer.color;
        color.a *= 0.45f;
        afterimageRenderer.color = color;
        StartCoroutine(FadeUnderSlashAfterimage(afterimageRenderer));
    }

    private IEnumerator FadeUnderSlashAfterimage(SpriteRenderer afterimageRenderer)
    {
        const float duration = 0.2f;
        Color originalColor = afterimageRenderer.color;
        float elapsed = 0f;

        while (elapsed < duration && afterimageRenderer != null)
        {
            Color color = originalColor;
            color.a *= 1f - elapsed / duration;
            afterimageRenderer.color = color;
            elapsed += Time.deltaTime;
            yield return null;
        }

        if (afterimageRenderer != null)
            Destroy(afterimageRenderer.gameObject);
    }

    public void BossUnderSlashHit()
    {
        if (isDead || isCutscenePlaying || !isUnderSlashPatternPlaying || underSlashEventTriggered)
            return;

        underSlashEventTriggered = true;
        if (!TryGetArenaBounds(out Bounds arenaBounds) ||
            !TryGetBossWallBounds(out float wallLeftX, out float wallRightX) ||
            !TryGetGroundY((wallLeftX + wallRightX) * 0.5f, arenaBounds, out float groundY))
        {
            Debug.LogError("Could not determine the boss room floor for the under-slash hit.", this);
            return;
        }

        float wallSpan = wallRightX - wallLeftX;
        float wallCenterX = (wallLeftX + wallRightX) * 0.5f;
        Vector2 effectPosition = new Vector2(wallCenterX, groundY);
        ShowUnderSlashEffect(effectPosition);

        Collider2D[] hits = Physics2D.OverlapBoxAll(
            new Vector2(wallCenterX, groundY + underSlashAttackHeight * 0.5f),
            new Vector2(wallSpan, underSlashAttackHeight),
            0f,
            playerLayer);
        ApplyDamage(hits, new HashSet<IDamageable>(), underSlashDamage);
    }

    public void BossUnderPunchHit()
    {
        if (isDead || isCutscenePlaying || !isUnderPunchPatternPlaying || underPunchEventTriggered)
            return;

        underPunchEventTriggered = true;
        Vector2 hitCenter = bossSpriteRenderer != null
            ? new Vector2(bossSpriteRenderer.bounds.center.x, bossSpriteRenderer.bounds.min.y)
            : new Vector2(transform.position.x, transform.position.y);

        ShowUnderPunchRing(hitCenter);

        Collider2D[] hits = Physics2D.OverlapCircleAll(hitCenter, underPunchRadius, playerLayer);
        HashSet<PlayerStat> damagedPlayers = new HashSet<PlayerStat>();
        foreach (Collider2D hit in hits)
        {
            if (hit == null)
                continue;

            PlayerStat player = hit.GetComponentInParent<PlayerStat>();
            if (player == null)
                continue;

            DamageUtility.TryApplyDamage(player, underPunchDamage, damagedPlayers);
        }

        PlayerStat targetPlayer = playerTransform != null
            ? playerTransform.GetComponentInParent<PlayerStat>()
            : PlayerStat.FindAnyInScene();
        if (targetPlayer != null)
        {
            float horizontalOffset = targetPlayer.transform.position.x - transform.position.x;
            float horizontalDirection = Mathf.Abs(horizontalOffset) > 0.001f
                ? Mathf.Sign(horizontalOffset)
                : isFacingLeft ? 1f : -1f;

            Rigidbody2D playerRigidbody = targetPlayer.GetComponent<Rigidbody2D>();
            targetPlayer.ApplyKnockback(
                Vector2.right * horizontalDirection * underPunchKnockbackImpulse,
                playerRigidbody);
        }
    }

    public void BossJumpStrikeHit()
    {
        if (isDead || isCutscenePlaying || !isJumpStrikePatternPlaying || jumpStrikeEventTriggered)
            return;

        jumpStrikeEventTriggered = true;
        LandOnGround(jumpStrikeTargetX, jumpStrikeGroundY);
        DamageJumpStrikeTarget();

        Vector3 landingPosition = transform.position;
        Vector3 effectPosition = (jumpStrikeStartPosition + landingPosition) * 0.5f;
        SpawnJumpStrikeEffect1(effectPosition);
        SpawnJumpStrikeEffect2(new Vector3(
            jumpStrikeTargetX,
            jumpStrikeGroundY + jumpStrikeEffect2GroundOffset,
            transform.position.z));
    }

    private void DamageJumpStrikeTarget()
    {
        PlayerStat targetPlayer = playerTransform != null
            ? playerTransform.GetComponentInParent<PlayerStat>()
            : PlayerStat.FindAnyInScene();

        if (targetPlayer != null)
            targetPlayer.TakeDamage(jumpStrikeDamage);
    }

    private void SpawnJumpStrikeEffect1(Vector3 position)
    {
        if (jumpStrikeEffect1 == null)
        {
            Debug.LogError("JumpStrikeEffect1 reference is missing.", this);
            return;
        }

        GameObject effectObject = Instantiate(
            jumpStrikeEffect1,
            position,
            jumpStrikeEffect1.transform.rotation);
        effectObject.SetActive(true);

        Animator effectAnimator = effectObject.GetComponent<Animator>();
        if (effectAnimator == null ||
            !effectAnimator.HasState(0, Animator.StringToHash("Base Layer.JumpStrikeEffect")))
        {
            Debug.LogError("JumpStrikeEffect1 requires the JumpStrikeEffect animation state.", effectObject);
            Destroy(effectObject);
            return;
        }

        SpriteRenderer effectRenderer = effectObject.GetComponent<SpriteRenderer>();
        if (effectRenderer != null && bossSpriteRenderer != null)
        {
            effectRenderer.sortingLayerID = bossSpriteRenderer.sortingLayerID;
            effectRenderer.sortingOrder = bossSpriteRenderer.sortingOrder + 1;
        }

        effectAnimator.Play("JumpStrikeEffect", 0, 0f);
        StartCoroutine(DestroyJumpStrikeEffectAfterAnimation(effectAnimator));
    }

    private IEnumerator DestroyJumpStrikeEffectAfterAnimation(Animator effectAnimator)
    {
        while (effectAnimator != null)
        {
            AnimatorStateInfo stateInfo = effectAnimator.GetCurrentAnimatorStateInfo(0);
            if (stateInfo.IsName("JumpStrikeEffect") && stateInfo.normalizedTime >= 1f)
                break;

            yield return null;
        }

        if (effectAnimator != null)
            Destroy(effectAnimator.gameObject);
    }

    private void SpawnJumpStrikeEffect2(Vector3 position)
    {
        if (jumpStrikeEffect2 == null)
        {
            Debug.LogError("JumpStrikeEffect2 reference is missing.", this);
            return;
        }

        GameObject effectObject = Instantiate(
            jumpStrikeEffect2,
            position,
            jumpStrikeEffect2.transform.rotation);
        effectObject.SetActive(true);

        SpriteRenderer effectRenderer = effectObject.GetComponent<SpriteRenderer>();
        if (effectRenderer == null)
        {
            Debug.LogError("JumpStrikeEffect2 requires a SpriteRenderer.", effectObject);
            Destroy(effectObject);
            return;
        }

        if (bossSpriteRenderer != null)
        {
            effectRenderer.sortingLayerID = bossSpriteRenderer.sortingLayerID;
            effectRenderer.sortingOrder = bossSpriteRenderer.sortingOrder + 1;
        }

        StartCoroutine(FadeAndDestroyJumpStrikeEffect2(effectObject, effectRenderer));
    }

    private IEnumerator FadeAndDestroyJumpStrikeEffect2(
        GameObject effectObject,
        SpriteRenderer effectRenderer)
    {
        Color originalColor = effectRenderer.color;
        float duration = Mathf.Max(0.01f, jumpStrikeEffect2FadeDuration);
        float elapsed = 0f;

        while (elapsed < duration && effectRenderer != null)
        {
            Color color = originalColor;
            color.a *= 1f - elapsed / duration;
            effectRenderer.color = color;
            elapsed += Time.deltaTime;
            yield return null;
        }

        if (effectObject != null)
            Destroy(effectObject);
    }

    private void ShowUnderPunchRing(Vector2 center)
    {
        if (!TryGetLineEffectMaterial())
            return;

        if (underPunchRingRoutine != null)
            StopCoroutine(underPunchRingRoutine);
        if (underPunchRingObject != null)
            Destroy(underPunchRingObject);

        underPunchRingObject = new GameObject("BossUnderPunchRing");
        underPunchRingRenderer = underPunchRingObject.AddComponent<LineRenderer>();
        underPunchRingRenderer.useWorldSpace = true;
        underPunchRingRenderer.loop = true;
        underPunchRingRenderer.positionCount = 32;
        underPunchRingRenderer.startWidth = underPunchRingWidth;
        underPunchRingRenderer.endWidth = underPunchRingWidth;
        underPunchRingRenderer.startColor = Color.yellow;
        underPunchRingRenderer.endColor = Color.yellow;
        underPunchRingRenderer.sharedMaterial = lineEffectMaterial;
        if (bossSpriteRenderer != null)
        {
            underPunchRingRenderer.sortingLayerID = bossSpriteRenderer.sortingLayerID;
            underPunchRingRenderer.sortingOrder = bossSpriteRenderer.sortingOrder + 2;
        }

        float expansionRadius = GetUnderPunchRingExpansionRadius(center);
        underPunchRingRoutine = StartCoroutine(AnimateUnderPunchRing(center, expansionRadius));
    }

    private float GetUnderPunchRingExpansionRadius(Vector2 center)
    {
        Camera effectCamera = Camera.main;
        if (effectCamera == null)
            effectCamera = FindAnyObjectByType<Camera>();

        if (effectCamera == null)
        {
            Debug.LogWarning("Could not find a camera to size the under-punch ring to the screen.", this);
            return Mathf.Max(underPunchRadius * 10f, 10f);
        }

        Vector3 centerPosition = new Vector3(center.x, center.y, transform.position.z);
        float depth = Vector3.Dot(centerPosition - effectCamera.transform.position, effectCamera.transform.forward);
        Rect viewport = effectCamera.pixelRect;
        Vector3 bottomLeft = effectCamera.ScreenToWorldPoint(new Vector3(viewport.xMin, viewport.yMin, depth));
        Vector3 bottomRight = effectCamera.ScreenToWorldPoint(new Vector3(viewport.xMax, viewport.yMin, depth));
        Vector3 topLeft = effectCamera.ScreenToWorldPoint(new Vector3(viewport.xMin, viewport.yMax, depth));
        Vector3 topRight = effectCamera.ScreenToWorldPoint(new Vector3(viewport.xMax, viewport.yMax, depth));
        float farthestScreenCorner = Mathf.Max(
            Vector2.Distance(center, bottomLeft),
            Vector2.Distance(center, bottomRight),
            Vector2.Distance(center, topLeft),
            Vector2.Distance(center, topRight));
        return farthestScreenCorner + Mathf.Max(underPunchRadius, underPunchRingWidth);
    }

    private IEnumerator AnimateUnderPunchRing(Vector2 center, float expansionRadius)
    {
        float duration = Mathf.Max(0.01f, underPunchRingDuration);
        float elapsed = 0f;
        while (elapsed < duration && underPunchRingRenderer != null)
        {
            float progress = elapsed / duration;
            float radius = Mathf.Lerp(
                Mathf.Min(underPunchRingStartRadius, underPunchRadius),
                expansionRadius,
                progress);
            Color color = Color.yellow;
            color.a = 1f - progress;
            underPunchRingRenderer.startColor = color;
            underPunchRingRenderer.endColor = color;

            for (int i = 0; i < underPunchRingRenderer.positionCount; i++)
            {
                float angle = 2f * Mathf.PI * i / underPunchRingRenderer.positionCount;
                Vector3 point = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
                underPunchRingRenderer.SetPosition(i, point);
            }

            elapsed += Time.deltaTime;
            yield return null;
        }

        if (underPunchRingObject != null)
            Destroy(underPunchRingObject);
        underPunchRingObject = null;
        underPunchRingRenderer = null;
        underPunchRingRoutine = null;
    }

    private void CacheUnderSlashEffect()
    {
        if (underSlashEffectObject == null)
        {
            Debug.LogError("UnderSlashEffect scene object is not assigned.", this);
            return;
        }

        underSlashEffectRenderer = underSlashEffectObject.GetComponent<SpriteRenderer>();
        if (underSlashEffectRenderer == null)
        {
            Debug.LogError("UnderSlashEffect scene object is missing a SpriteRenderer.", underSlashEffectObject);
            return;
        }

        underSlashEffectRenderer.sortingLayerID = bossSpriteRenderer != null
            ? bossSpriteRenderer.sortingLayerID
            : 0;
        underSlashEffectRenderer.sortingOrder = 100;
        underSlashEffectOriginalColor = underSlashEffectRenderer.color;
        underSlashEffectRenderer.enabled = false;
    }

    private void ShowUnderSlashEffect(Vector2 position)
    {
        if (underSlashEffectObject == null || underSlashEffectRenderer == null)
        {
            Debug.LogError("Boss under-slash effect sprite is not assigned.", this);
            return;
        }

        if (underSlashEffectFadeRoutine != null)
            StopCoroutine(underSlashEffectFadeRoutine);

        underSlashEffectObject.transform.position = position;
        underSlashEffectRenderer.flipX = !isFacingLeft;
        underSlashEffectRenderer.color = underSlashEffectOriginalColor;
        underSlashEffectRenderer.enabled = true;
        underSlashEffectFadeRoutine = StartCoroutine(FadeOutUnderSlashEffect());
    }

    private IEnumerator FadeOutUnderSlashEffect()
    {
        float elapsed = 0f;
        while (elapsed < underSlashEffectFadeDuration)
        {
            Color color = underSlashEffectOriginalColor;
            color.a *= 1f - elapsed / Mathf.Max(0.01f, underSlashEffectFadeDuration);
            underSlashEffectRenderer.color = color;
            elapsed += Time.deltaTime;
            yield return null;
        }

        Color fadedColor = underSlashEffectOriginalColor;
        fadedColor.a = 0f;
        underSlashEffectRenderer.color = fadedColor;
        underSlashEffectRenderer.enabled = false;
        underSlashEffectFadeRoutine = null;
    }

    private IEnumerator WaitForNormalAttackAnimation()
    {
        if (animator == null || string.IsNullOrEmpty(normalAttackAnimation))
            yield break;

        while (!isDead && !isCutscenePlaying &&
               animator.GetCurrentAnimatorStateInfo(0).IsName(normalAttackAnimation))
        {
            yield return null;
        }
    }

    public void BossNormalAttackFlash()
    {
        if (!isDead && !isCutscenePlaying)
            normalAttackEventTriggered = true;
    }

    public void BossStrikeHit()
    {
        if (isDead || isCutscenePlaying || !isStrikePatternPlaying || strikeEventTriggered)
            return;

        strikeEventTriggered = true;
        Vector2 direction = isFacingLeft ? Vector2.left : Vector2.right;
        Vector2 spriteCenter = bossSpriteRenderer != null
            ? bossSpriteRenderer.bounds.center
            : transform.position;
        Vector2 attackCenter = spriteCenter + direction * (strikeRange * 0.5f);
        Collider2D[] hits = Physics2D.OverlapBoxAll(attackCenter,
            new Vector2(strikeRange, strikeWidth), 0f, playerLayer);

        HashSet<IDamageable> damagedTargets = new HashSet<IDamageable>();
        ApplyDamage(hits, damagedTargets, strikeDamage);

        ShowStrikeEffect(attackCenter);
        cameraFollow?.Shake(strikeCameraShakeDuration, strikeCameraShakeMagnitude);
    }

    private IEnumerator MoveToAttackDistance()
    {
        while (!isDead && playerTransform != null &&
               Mathf.Abs(playerTransform.position.x - transform.position.x) > stopDistance)
        {
            Vector3 position = transform.position;
            float moveDirection = Mathf.Sign(playerTransform.position.x - transform.position.x);
            float desiredDistance = Mathf.Min(Mathf.Abs(playerTransform.position.x - transform.position.x),
                GetMoveSpeed() * Time.deltaTime);
            float moveDistance = GetSafeTravelDistance(Vector2.right * moveDirection, desiredDistance);
            position.x += moveDirection * moveDistance;
            transform.position = position;
            UpdateFacingFromMovement();

            if (moveDistance < desiredDistance)
                yield break;

            yield return null;
        }
    }

    private IEnumerator MoveBetweenPatterns(float duration)
    {
        float elapsed = 0f;
        float targetSide = Random.value < 0.5f ? -1f : 1f;

        while (!isDead && !isCutscenePlaying && playerTransform != null && elapsed < duration)
        {
            float targetX = playerTransform.position.x + targetSide * stopDistance;
            Vector3 position = transform.position;
            float moveDirection = Mathf.Sign(targetX - transform.position.x);
            float desiredDistance = Mathf.Min(Mathf.Abs(targetX - transform.position.x),
                GetMoveSpeed() * Time.deltaTime);
            float moveDistance = GetSafeTravelDistance(Vector2.right * moveDirection, desiredDistance);
            position.x += moveDirection * moveDistance;
            transform.position = position;
            UpdateFacingFromMovement();

            if (moveDistance < desiredDistance)
                yield break;

            elapsed += Time.deltaTime;
            yield return null;
        }
    }

    private IEnumerator ExecuteNormalAttack()
    {
        Vector2 startPosition = transform.position;
        Vector2 direction = isFacingLeft ? Vector2.left : Vector2.right;
        float dashDistance = GetSafeTravelDistance(direction, teleportDistance);
        Vector2 destination = startPosition + direction * dashDistance;

        transform.position = new Vector3(destination.x, transform.position.y, transform.position.z);
        UpdateFacingFromMovement();
        Vector2 effectPosition = (Vector2)transform.position + direction * Mathf.Max(0f, effectForwardOffset);
        ShowAttackEffect(effectPosition, direction);

        HashSet<IDamageable> damagedTargets = new HashSet<IDamageable>();
        float elapsed = 0f;
        while (elapsed < attackWindow)
        {
            DamageTargetsInAttackArea(startPosition, destination, damagedTargets);
            elapsed += Time.deltaTime;
            yield return null;
        }

        yield return FadeOutAttackEffect();
    }

    private float GetSafeTravelDistance(Vector2 direction, float desiredDistance)
    {
        desiredDistance = Mathf.Max(0f, desiredDistance);
        if (desiredDistance <= 0f || wallLayer.value == 0)
            return desiredDistance;

        RaycastHit2D wallHit = Physics2D.CircleCast(transform.position, Mathf.Max(0f, wallCheckRadius),
            direction, desiredDistance, wallLayer);
        if (wallHit.collider == null)
            return desiredDistance;

        return Mathf.Clamp(wallHit.distance - Mathf.Max(0f, wallPadding), 0f, desiredDistance);
    }

    private void DamageTargetsInAttackArea(Vector2 startPosition, Vector2 destination,
        HashSet<IDamageable> damagedTargets)
    {
        Vector2 travel = destination - startPosition;
        float distance = travel.magnitude;
        Vector2 direction = distance > 0f ? travel / distance : Vector2.right;
        RaycastHit2D[] pathHits = Physics2D.CircleCastAll(startPosition, attackPathRadius,
            direction, distance, playerLayer.value);
        Collider2D[] effectHits = Physics2D.OverlapCircleAll(destination, effectRadius, playerLayer);

        ApplyPathDamage(pathHits, damagedTargets);
        ApplyDamage(effectHits, damagedTargets, GetAttackDamage());
    }

    private void ApplyPathDamage(RaycastHit2D[] hits, HashSet<IDamageable> damagedTargets)
    {
        foreach (RaycastHit2D hit in hits)
        {
            if (hit.collider != null)
                ApplyDamage(hit.collider, damagedTargets, GetAttackDamage());
        }
    }

    private void ApplyDamage(Collider2D[] hits, HashSet<IDamageable> damagedTargets, float damage)
    {
        foreach (Collider2D hit in hits)
        {
            ApplyDamage(hit, damagedTargets, damage);
        }
    }

    private void ApplyDamage(Collider2D hit, HashSet<IDamageable> damagedTargets, float damage)
    {
        if (hit == null || hit.GetComponentInParent<PlayerStat>() == null)
            return;

        IDamageable damageable = hit.GetComponentInParent<IDamageable>();
        DamageUtility.TryApplyDamage(damageable, damage, damagedTargets);
    }

    private void PlayNormalAttackAnimation()
    {
        if (bossAnimation != null)
        {
            bossAnimation.PlayAttackAnimation();
            return;
        }

        if (animator != null && !string.IsNullOrEmpty(normalAttackAnimation))
            animator.Play(normalAttackAnimation, 0, 0f);
    }

    private void ShowAttackEffect(Vector2 position, Vector2 direction)
    {
        if (normalAttackEffect == null) return;

        normalAttackEffect.transform.position = position;
        normalAttackEffect.SetActive(true);
        for (int i = 0; i < effectRenderers.Length; i++)
        {
            effectRenderers[i].enabled = true;
            effectRenderers[i].color = effectOriginalColors[i];
            effectRenderers[i].flipX = effectOriginalFlipX[i] ^ (direction.x < 0f);
        }
    }

    private IEnumerator FadeOutAttackEffect()
    {
        if (normalAttackEffect == null) yield break;

        float elapsed = 0f;
        while (elapsed < effectFadeDuration)
        {
            float alpha = 1f - elapsed / Mathf.Max(0.01f, effectFadeDuration);
            for (int i = 0; i < effectRenderers.Length; i++)
            {
                Color color = effectOriginalColors[i];
                color.a *= alpha;
                effectRenderers[i].color = color;
            }

            elapsed += Time.deltaTime;
            yield return null;
        }

        normalAttackEffect.SetActive(false);
    }

    private void CacheStrikeEffect()
    {
        if (strikeEffectObject == null)
            return;

        strikeEffectRenderer = strikeEffectObject.GetComponent<SpriteRenderer>();
        if (strikeEffectRenderer == null)
        {
            Debug.LogError("Strike effect object is missing a SpriteRenderer.", strikeEffectObject);
            return;
        }

        if (bossSpriteRenderer != null)
        {
            strikeEffectRenderer.sortingLayerID = bossSpriteRenderer.sortingLayerID;
            strikeEffectRenderer.sortingOrder = bossSpriteRenderer.sortingOrder + 1;
        }

        strikeEffectOriginalColor = strikeEffectRenderer.color;
        strikeEffectObject.SetActive(false);
    }

    private void ShowStrikeEffect(Vector2 position)
    {
        if (strikeEffectObject == null)
            return;

        if (strikeEffectFadeRoutine != null)
            StopCoroutine(strikeEffectFadeRoutine);

        strikeEffectObject.transform.position = position;
        strikeEffectRenderer.flipX = isFacingLeft;
        strikeEffectRenderer.color = strikeEffectOriginalColor;
        strikeEffectObject.SetActive(true);
        strikeEffectFadeRoutine = StartCoroutine(FadeOutStrikeEffect());
    }

    private IEnumerator FadeOutStrikeEffect()
    {
        float elapsed = 0f;
        while (elapsed < strikeEffectFadeDuration)
        {
            Color color = strikeEffectOriginalColor;
            color.a *= 1f - elapsed / Mathf.Max(0.01f, strikeEffectFadeDuration);
            strikeEffectRenderer.color = color;
            elapsed += Time.deltaTime;
            yield return null;
        }

        strikeEffectObject.SetActive(false);
        strikeEffectFadeRoutine = null;
    }

    private void CacheEffectRenderers()
    {
        if (normalAttackEffect == null) return;

        effectRenderers = normalAttackEffect.GetComponentsInChildren<SpriteRenderer>(true);
        effectOriginalColors = new Color[effectRenderers.Length];
        effectOriginalFlipX = new bool[effectRenderers.Length];
        for (int i = 0; i < effectRenderers.Length; i++)
        {
            effectOriginalColors[i] = effectRenderers[i].color;
            effectOriginalFlipX[i] = effectRenderers[i].flipX;
        }
        normalAttackEffect.SetActive(false);
    }

    private void UpdateFacingFromMovement()
    {
        float horizontalMovement = transform.position.x - previousPosition.x;
        previousPosition = transform.position;

        if (isAttackPatternPlaying)
            return;

        if (Mathf.Abs(horizontalMovement) <= 0.001f)
            return;

        isFacingLeft = horizontalMovement < 0f;

        if (bossSpriteRenderer != null)
            bossSpriteRenderer.flipX = !isFacingLeft;
    }

    private void FacePlayer()
    {
        if (isAttackPatternPlaying || playerTransform == null)
            return;

        float horizontalDirection = playerTransform.position.x - transform.position.x;
        if (Mathf.Abs(horizontalDirection) <= 0.001f)
            return;

        isFacingLeft = horizontalDirection < 0f;
        ApplyFacingDirection();
    }

    private void ApplyFacingDirection()
    {
        if (bossSpriteRenderer != null)
            bossSpriteRenderer.flipX = !isFacingLeft;
    }

    private void FindPlayer()
    {
        PlayerStat player = PlayerStat.FindAnyInScene();
        if (player != null) playerTransform = player.transform;
    }

    private float GetMoveSpeed()
    {
        return bossStat != null ? bossStat.MoveSpeed : moveSpeed;
    }

    private float GetAttackDamage()
    {
        return normalAttackDamage;
    }

    public void SetPhase(int phaseIndex)
    {
        if (phaseIndex == 1)
            currentPhase = BossPhase.PhaseOne;
    }

    public void StopBattle()
    {
        isDead = true;
        isJumpStrikePatternPlaying = false;
        jumpStrikeEventTriggered = false;
        if (battleRoutine != null)
            StopCoroutine(battleRoutine);
        ClearLightConcentrationVisuals();
    }

    public void BeginCutscene()
    {
        if (isDead) return;

        isCutscenePlaying = true;
        isAttackPatternPlaying = false;
        normalAttackEventTriggered = false;
        isUnderPunchPatternPlaying = false;
        underPunchEventTriggered = false;
        isJumpStrikePatternPlaying = false;
        jumpStrikeEventTriggered = false;
        if (battleRoutine != null)
        {
            StopCoroutine(battleRoutine);
            battleRoutine = null;
        }

        if (normalAttackEffect != null)
            normalAttackEffect.SetActive(false);

        ClearLightConcentrationVisuals();

        if (bossAnimation != null)
            bossAnimation.SetCutsceneMode(true);
    }

    public void EndCutscene()
    {
        if (isDead) return;

        isCutscenePlaying = false;
        if (bossAnimation != null)
            bossAnimation.SetCutsceneMode(false);
        StartBattle();
    }

    public void StartBattle()
    {
        if (isDead || isCutscenePlaying || battleRoutine != null)
            return;

        battleRoutine = StartCoroutine(BattleRoutine());
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, stopDistance);
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, effectRadius);
    }
}
