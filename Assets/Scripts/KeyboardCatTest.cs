using UnityEngine;

public class KeyboardCatTest : MonoBehaviour
{
    [SerializeField] private IpadAnimationSender animationSender;

    private void Update()
    {
        if (animationSender == null)
        {
            return;
        }

        if (Input.GetKeyDown(KeyCode.F))
        {
            animationSender.SendAnimation("fire", "all");
            Debug.Log("[KeyboardCatTest] fire");
        }

        if (Input.GetKeyDown(KeyCode.I))
        {
            animationSender.SendAnimation("idle", "all");
            Debug.Log("[KeyboardCatTest] idle");
        }
    }
}