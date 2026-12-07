
using UnityEngine;

public enum ArmyFaction
{
    Player,
    Enemy
}

[CreateAssetMenu(
    fileName = "NewArmyData",
    menuName = "SRPG/Army Data"
)]
public class ArmyData : ScriptableObject
{
    [Header("Basic Information")]
    [SerializeField] private string armyName = "Infantry";

    [Tooltip("Shown on the unit card. Leave empty to keep the card's default image.")]
    [SerializeField] private Sprite portrait;

    [Header("Combat Stats")]
    [SerializeField] private int maxHP = 100;
    [SerializeField] private int attack = 20;
    [SerializeField] private int defense = 10;

    [Header("Movement")]
    [SerializeField] private int movementRange = 3;
    [SerializeField] private int attackRange = 1;

    [Header("Combat")]
    [SerializeField] private float attackInterval = 1.5f;

    public string ArmyName => armyName;
    public Sprite Portrait => portrait;
    public int MaxHP => maxHP;
    public int Attack => attack;
    public int Defense => defense;
    public int MovementRange => movementRange;
    public int AttackRange => attackRange;
    public float AttackInterval => attackInterval;
}
