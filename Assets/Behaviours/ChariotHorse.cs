using UnityEngine;

// Builds a simple low-poly horse in front of the car so the forward direction is
// obvious — it reads as a horse pulling the chariot. Purely cosmetic: all
// colliders are stripped so the horse never catches on maze walls. The car's
// forward is +Z, so everything is placed ahead along local +Z.
public class ChariotHorse : MonoBehaviour
{
    public Material horseMaterial;
    public float forwardOffset = 2.6f; // how far ahead of the car the horse sits

    void Start()
    {
        Transform horse = new GameObject("Horse").transform;
        horse.SetParent(transform, false);
        horse.localPosition = new Vector3(0f, 0f, forwardOffset);

        // Harness pole linking the chariot to the horse.
        AddBox(horse, "Harness", new Vector3(0f, 0.5f, -1.1f), new Vector3(0.12f, 0.12f, 1.6f));

        // Torso.
        AddBox(horse, "Torso", new Vector3(0f, 1.0f, 0f), new Vector3(0.7f, 0.8f, 2.0f));

        // Neck, tilted up toward the front.
        Transform neck = AddBox(horse, "Neck", new Vector3(0f, 1.5f, 1.05f), new Vector3(0.4f, 1.0f, 0.4f));
        neck.localRotation = Quaternion.Euler(-40f, 0f, 0f);

        // Head.
        AddBox(horse, "Head", new Vector3(0f, 2.0f, 1.5f), new Vector3(0.4f, 0.45f, 0.85f));

        // Legs.
        AddBox(horse, "Leg FL", new Vector3(-0.25f, 0.5f, 0.7f), new Vector3(0.18f, 1.0f, 0.18f));
        AddBox(horse, "Leg FR", new Vector3(0.25f, 0.5f, 0.7f), new Vector3(0.18f, 1.0f, 0.18f));
        AddBox(horse, "Leg BL", new Vector3(-0.25f, 0.5f, -0.7f), new Vector3(0.18f, 1.0f, 0.18f));
        AddBox(horse, "Leg BR", new Vector3(0.25f, 0.5f, -0.7f), new Vector3(0.18f, 1.0f, 0.18f));

        // Tail.
        Transform tail = AddBox(horse, "Tail", new Vector3(0f, 1.1f, -1.05f), new Vector3(0.15f, 0.6f, 0.15f));
        tail.localRotation = Quaternion.Euler(30f, 0f, 0f);
    }

    Transform AddBox(Transform parent, string name, Vector3 localPos, Vector3 localScale)
    {
        var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
        box.name = name;
        box.transform.SetParent(parent, false);
        box.transform.localPosition = localPos;
        box.transform.localScale = localScale;
        Destroy(box.GetComponent<Collider>()); // cosmetic only
        if (horseMaterial != null)
            box.GetComponent<MeshRenderer>().material = horseMaterial;
        return box.transform;
    }
}
