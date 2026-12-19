using UnityEngine;

public class LeverAnim1 : MonoBehaviour
{
    public Animator animator;
    private bool pressed = false;

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Physical") && animator != null)
        {
            pressed = !pressed;
            animator.SetFloat("Dir", pressed ? 1f : -1f);
            animator.Play("LeverModelPress", 0, pressed ? 0f : 1f);
        }
    }
}
