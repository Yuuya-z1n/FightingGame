using System.Collections;
using UnityEngine;

public class DummyHurtBox : MonoBehaviour
{
    [Header("ダミーの設定")]
    [SerializeField] private Animator animator;

    [Header("被弾アニメーション")]
    [SerializeField] private string hitAnimationState = "Hit";
        
    [Header("所有者情報")]
    [SerializeField] private GameObject owner;

    public GameObject Owner => owner;

    public int TotalHitStun { get; private set; }
    public int RemainingHitStun { get; private set; }
    public bool IsInHitStun { get; private set; }

    private Coroutine hitStunCoroutine;

    private void Awake()
    {
        if (owner == null)
            owner = transform.root.gameObject;

        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        if (animator == null)
            Debug.LogError($"{name}: Animatorが設定されていません。");
    }

    public void TakeHit(int hitStun)
    {
        if (hitStun <= 0)
            return;

        if (hitStunCoroutine != null)
            StopCoroutine(hitStunCoroutine);

        hitStunCoroutine = StartCoroutine(HitStunSequence(hitStun));
    }

    private IEnumerator HitStunSequence(int frames)
    {
        TotalHitStun = frames;
        RemainingHitStun = frames;
        IsInHitStun = true;

        if (animator != null)
            animator.Play(hitAnimationState, 0, 0f);

        for (int i = 0; i < frames; i++)
        {
            yield return new WaitForSeconds(1f / 60f);
            RemainingHitStun--;
        }

        RemainingHitStun = 0;
        IsInHitStun = false;
        hitStunCoroutine = null;
    }
}
