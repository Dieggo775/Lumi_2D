using UnityEngine;

/// <summary>
/// Compatibilidade entre versões da Unity:
/// na Unity 6 a propriedade se chama "linearVelocity"; nas versões anteriores, "velocity".
/// Assim o resto do código funciona em qualquer uma das duas.
/// </summary>
public static class Rigidbody2DExtensions
{
    public static Vector2 GetVelocity(this Rigidbody2D rb)
    {
#if UNITY_6000_0_OR_NEWER
        return rb.linearVelocity;
#else
        return rb.velocity;
#endif
    }

    public static void SetVelocity(this Rigidbody2D rb, Vector2 value)
    {
#if UNITY_6000_0_OR_NEWER
        rb.linearVelocity = value;
#else
        rb.velocity = value;
#endif
    }
}
