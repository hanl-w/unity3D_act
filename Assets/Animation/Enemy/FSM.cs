using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public enum EnemyState
{
    Idle,
    Patrol,
    Chase,     
    Attack,
    Defense,
    Return 
}

public class Parameter
{
    public int health;
    public float idleTime = 2f;
    public float patrolRadius = 10f;
    public float moveSpeed = 1f;

    public float chaseRange = 10f;          // 追击触发距离
    public float meleeStartDistance = 4f;          // 攻击距离
    public float loseChaseRange = 15f;      // 脱离追击距离
    public float attackCooldown = 5f;       // 攻击冷却
    public float defenseDuration = 1.5f;    // 防御持续时间
    public float optimalAttackDistance = 3f;   // 最佳发起攻击距离
    public Transform playerTransform;       // 玩家位置
    public NavMeshAgent agent;
    public Animator animator;
    public Vector3 startPosition;           // 初始出生点
    public float lastAttackTime;
    public PlayerController playerController; 
    public Health enemyHealth;



    public void DisableAgentControl()
    {
        if (agent == null) return;
        agent.updatePosition = false;
        agent.updateRotation = false;
    }

    // 开启 Agent 控制，恢复正常导航
    public void EnableAgentControl()
    {
        if (agent == null) return;
        // 重置 Agent 位置到当前 Transform，避免瞬移
        agent.Warp(agent.transform.position);
        agent.updatePosition = true;
        agent.updateRotation = true;
    }
}

public class FSM : MonoBehaviour
{
    public Parameter parameter = new Parameter();
    private EnemyIState currentState = null;
    private Dictionary<EnemyState, EnemyIState> states = new Dictionary<EnemyState, EnemyIState>();
    public bool useRootMotion;

    public int attackway=3;


    void Start()
    {
        // 从当前物体获取组件
        parameter.agent = GetComponent<NavMeshAgent>();
        parameter.animator = GetComponent<Animator>();
        parameter.startPosition = transform.position;
        parameter.agent.speed = parameter.moveSpeed;
        parameter.playerTransform = GameObject.FindGameObjectWithTag("Player").transform;
        parameter.playerController = parameter.playerTransform.GetComponent<PlayerController>();
        WeaponCollider weapon = GetComponentInChildren<WeaponCollider>();


        // 注册所有状态
        states[EnemyState.Idle] = new EnemyIdleState(this);
        states[EnemyState.Patrol] = new EnemyPatrolState(this);
        states[EnemyState.Chase] = new EnemyChaseState(this);
        states[EnemyState.Attack] = new EnemyAttackState(this);
        states[EnemyState.Defense] = new EnemyDefenseState(this);
        states[EnemyState.Return] = new EnemyReturnState(this);

        // 初始状态设为 Idle
        ChangeState(EnemyState.Idle);
    }

    void Update()
    {
        currentState?.Execute();
    }

    public void ChangeState(EnemyState newState)
    {


        currentState?.Exit();
        currentState = states[newState];
        currentState.Enter();
    }

    public WeaponCollider weaponCollider;   // 指向玩家刀上的 WeaponCollider 脚本

    public void WeaponEnable()
    {
        weaponCollider?.EnableCollider();
    }

    public void WeaponDisable()
    {
        weaponCollider?.DisableCollider();
    }

    void OnAnimatorMove()
    {
        if (!useRootMotion || parameter.animator == null)
            return;

        Vector3 nextPos = transform.position + parameter.animator.deltaPosition;

        NavMeshHit hit;
        if (parameter.agent != null &&
            parameter.agent.enabled &&
            NavMesh.SamplePosition(nextPos, out hit, 1.0f, NavMesh.AllAreas))
        {
            nextPos = hit.position;
            parameter.agent.nextPosition = nextPos;
        }

        transform.position = nextPos;

        if (!parameter.animator.GetBool("OnLockPlayer"))
            transform.rotation *= parameter.animator.deltaRotation;
    }




}