using UnityEngine;

// Turtle monster: every few seconds it hides in its shell, stops walking and
// blocks direct ball hits ("BLOCK"). Fire explosions, lightning and poison still hurt it.
[RequireComponent(typeof(Monster))]
public class ShellGuard : MonoBehaviour
{
    public float interval = 3.5f;       // seconds between guards
    public float duration = 1.6f;       // seconds in the shell
    public string defendState = "Defend";

    Monster monster;
    CharacterModel look;
    float nextGuard;
    float guardEnd;
    float savedSpeed;

    void Start()
    {
        monster = GetComponent<Monster>();
        look = GetComponent<CharacterModel>();
        nextGuard = Time.time + Random.Range(1f, interval);   // turtles don't all hide at once
    }

    void Update()
    {
        if (monster.IsDead)
        {
            monster.Blocking = false;
            return;
        }

        if (monster.Blocking)
        {
            if (Time.time >= guardEnd)
            {
                monster.Blocking = false;
                monster.speed = savedSpeed;
            }
            return;
        }

        if (Time.time >= nextGuard)
        {
            monster.Blocking = true;
            guardEnd = Time.time + duration;
            nextGuard = guardEnd + interval;
            savedSpeed = monster.speed;
            monster.speed = 0f;
            if (look != null) look.PlayAction(defendState, duration);
        }
    }
}
