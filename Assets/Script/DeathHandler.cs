using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using System.Collections;


public class DeathHandler : MonoBehaviour
{
    private Animator animator;
    private MonoBehaviour[] behaviours;
    private NavMeshAgent agent;
    private CharacterController characterController;
    public bool destroyAfterDeath;
    public float destroyDelay = 5f;
    private PlayerController playerController;
    private PlayerInput playerInput;
    public bool reloadSceneAfterDeath;
    public float reloadDelay = 3f;

    private IEnumerator ReloadSceneAfterDelay()
    {
        yield return new WaitForSeconds(reloadDelay);

        Scene currentScene = SceneManager.GetActiveScene();
        SceneManager.LoadScene(currentScene.name);
    }

    


    private void Awake()
    {
        animator = GetComponent<Animator>();
        agent = GetComponent<NavMeshAgent>();
        characterController = GetComponent<CharacterController>();
        playerController = GetComponent<PlayerController>();
        playerInput = GetComponent<PlayerInput>();
    }

    public void PlayDeath()
    {
        FSM fsm = GetComponent<FSM>();
        if (fsm != null)
            fsm.enabled = false;
        if (animator != null)
            animator.SetTrigger("Die");

        if (agent != null)
        {
            agent.isStopped = true;
            agent.enabled = false;
        }

        if (characterController != null)
            characterController.enabled = false;

        if (playerController != null)
        {
            playerController.enabled = false;
            playerController.lockTarget = null; // 确保死亡时不再锁定目标
        }
           


        if (playerInput != null)
            playerInput.enabled = false;

        if (characterController != null)
            characterController.enabled = false;


        if (destroyAfterDeath)
            Destroy(gameObject, destroyDelay);
        if (reloadSceneAfterDeath)
             StartCoroutine(ReloadSceneAfterDelay());

        // 尝试解锁技能
        EnemySkillUnlock skillUnlock = GetComponent<EnemySkillUnlock>();
        if (skillUnlock != null)
            skillUnlock.TryUnlock();

    }

}
