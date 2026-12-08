
using UnityEngine;

public enum ArmyFaction
{
    Player,
    Enemy
}

// Phase 1 unit classes. Cavalry is added in a later step.
public enum UnitClass
{
    Guard,
    Archer
}

[CreateAssetMenu(
    fileName = "NewArmyData",
    menuName = "SRPG/Army Data"
)]
public class ArmyData : ScriptableObject
{
    [Header("Basic Information")]
    [SerializeField] private string armyName = "Guard";
    [SerializeField] private UnitClass unitClass = UnitClass.Guard;

    [Tooltip("Sprite on the battle map. Leave empty to keep the Army prefab's default sprite.")]
    [SerializeField] private Sprite unitSprite;

    [Tooltip("Shown on the unit card. Leave empty to keep the card's default image.")]
    [SerializeField] private Sprite portrait;

    [Header("Combat Stats")]
    [SerializeField] private int maxHP = 100;
    [SerializeField] private int attack = 20;
    [SerializeField] private int defense = 10;

    [Header("Movement")]
    [Tooltip("Walking speed on the map, in world units per second.")]
    [SerializeField] private float moveSpeed = 2.5f;
    [SerializeField] private int movementRange = 3;

    [Header("Combat")]
    [Tooltip("Attack reach in tiles. 1 = adjacent (melee).")]
    [SerializeField] private int attackRange = 1;

    [Tooltip("Seconds between attacks. Lower is faster.")]
    [SerializeField] private float attackInterval = 1.5f;

    public string ArmyName => armyName;
    public UnitClass UnitClass => unitClass;
    public Sprite UnitSprite => unitSprite;
    public Sprite Portrait => portrait;
    public float MoveSpeed => moveSpeed;
    public int MaxHP => maxHP;
    public int Attack => attack;
    public int Defense => defense;
    public int MovementRange => movementRange;
    public int AttackRange => attackRange;
    public float AttackInterval => attackInterval;
}
