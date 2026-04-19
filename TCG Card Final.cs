using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace KonosubaTCG
{
    // ══════════════════════════════════════════════════════════════
    //  ENUMS
    // ══════════════════════════════════════════════════════════════
    enum CardType { Hero, Spell, Trap }
    enum Rarity { C, U, R, SR, SSR }
    enum GamePhase { Draw, Main, Battle, Enemy }
    enum StatusEffect { None, Burned, Frozen, Poisoned, Weakened }
    enum CardNumber
    {
        K1, K2, A1, A2, M1, M2, D1, D2, W1, W2, Y1, E1, VN1, MI1, CH1,
        BLD1, BLD2, HNS1, HNS2, SYL1, SYL2, WLB1, WLB2, VNR1, VNR2, DK1, DK2,
        S1, S2, S3, S4, S5, S6, S7, S8, S9, S10, S11, S12, S13, S14, S15,
        T1, T2, T3, T4, T5, T6
    }

    // ══════════════════════════════════════════════════════════════
    //  INTERFACES
    // ══════════════════════════════════════════════════════════════
    interface IAttackable
    {
        void ReceiveDamage(int amount);
        bool IsDefeated();
    }

    interface IDisplayable
    {
        void Display();
    }

    // ══════════════════════════════════════════════════════════════
    //  ATTACK MODEL
    // ══════════════════════════════════════════════════════════════
    class Attack
    {
        // Dictionary mapping attack codes to display names
        public static readonly Dictionary<string, string> AttackNames = new Dictionary<string, string>
        {
            { "normal",    "Normal Attack"    },
            { "special",   "Special Attack"   },
            { "explosion", "EXPLOSION!!"      },
            { "holy",      "Holy Strike"      },
            { "drain",     "Drain Touch"      },
            { "pierce",    "Pierce Strike"    },
            { "direct",    "Direct Attack"    },
            { "aoe",       "AOE Blast"        },
        };

        private readonly string _code;
        private readonly int _damage;
        private readonly bool _isSpecial;

        public string Code => _code;
        public int Damage => _damage;
        public bool IsSpecial => _isSpecial;
        public string Name => AttackNames.ContainsKey(_code) ? AttackNames[_code] : _code;

        public Attack(string code, int damage, bool isSpecial = false)
        {
            _code = code;
            _damage = damage;
            _isSpecial = isSpecial;
        }
    }

    // ══════════════════════════════════════════════════════════════
    //  CARD DEFINITION  (data record — loaded from file)
    // ══════════════════════════════════════════════════════════════
    class CardDef
    {
        // Core identity
        public string Id { get; init; }
        public CardNumber CardNum { get; set; }
        public string Name { get; init; }
        public CardType Type { get; init; }
        public int Cost { get; init; }
        public int Atk { get; init; }
        public int Def { get; init; }
        public int Hp { get; init; }
        public Rarity Rarity { get; init; }
        public string Effect { get; init; }
        public string Char { get; init; }

        public List<string> Tags { get; init; } = new List<string>();

        // Hero effects
        public int EnterDraw { get; init; }
        public int EnterHeal { get; init; }
        public int EnterDirect { get; init; }
        public bool AoeExplode { get; init; }
        public bool SelfTap { get; init; }
        public bool EnterStun { get; init; }
        public bool HandAtkBonus { get; init; }
        public bool ResurrectionShield { get; init; }
        public bool HandSteal { get; init; }
        public int DrainOnAtk { get; init; }
        public double StealChance { get; init; }
        public int StealAtk { get; init; }
        public int DrainHeal { get; init; }
        public bool SpellImmune { get; init; }
        public int MinDmgThreshold { get; init; }
        public int IronWall { get; init; }
        public int EnrageAtk { get; init; }
        public bool HolyDestroy { get; init; }
        public int EndHeal { get; init; }
        public int ManaDrain { get; init; }
        public bool Foresight { get; init; }
        public int GramDestroy { get; init; }
        public int HolyBonus { get; init; }
        public bool PierceAtk { get; init; }
        public int HealBossOnAtk { get; init; }
        public int PoisonTick { get; init; }
        public int DirectOnAtk { get; init; }
        public int BoneShield { get; init; }
        public int DeathKnightKill { get; init; }
        public int ExplosionBuff { get; init; }

        // Spell effects
        public int DirectDmg { get; init; }
        public int Heal { get; init; }
        public int Draw { get; init; }
        public bool LuckyDraw { get; init; }
        public int StealMana { get; init; }
        public int AtkBuff { get; init; }
        public int DefBuff { get; init; }
        public bool Permanent { get; init; }
        public int AllAtkBuff { get; init; }
        public List<string> DestroyType { get; init; }
        public int FieldAoe { get; init; }
        public int HolyAoe { get; init; }
        public int FieldAoePlayer { get; init; }
        public bool FreezeOne { get; init; }
        public bool Bounce { get; init; }
        public int EnemyHeal { get; init; }
        public int AntiHoly { get; init; }

        // Trap effects
        public bool BlocksAtk { get; init; }
        public bool DestroyTapped { get; init; }
        public int DebuffAllAtk { get; init; }
        public bool ForceTaunt { get; init; }

        public bool HasTag(string tag) => Tags.Contains(tag);
    }

    // ══════════════════════════════════════════════════════════════
    //  CARD INSTANCE  (live card in play)
    // ══════════════════════════════════════════════════════════════
    abstract class Card : IAttackable
    {
        private static int _nextUid = 1;

        private readonly int _uid;
        private readonly CardDef _def;
        private int _curHp;
        private int _curAtk;
        private int _curDef;
        private bool _tapped;
        private bool _stunned;
        private bool _forceTauntActive;
        private bool _resurrectionShield;
        private StatusEffect _status = StatusEffect.None;
        private int _statusTurns;

        public int Uid => _uid;
        public CardDef Def => _def;
        public int CurHp => _curHp;
        public int CurAtk => _curAtk;
        public int CurDef => _curDef;
        public bool Tapped => _tapped;
        public bool Stunned => _stunned;
        public bool ForceTauntActive => _forceTauntActive;
        public bool ResurrectionShield => _resurrectionShield;
        public StatusEffect Status => _status;
        public int StatusTurns => _statusTurns;

        protected Card(CardDef def)
        {
            _uid = _nextUid++;
            _def = def;
            _curHp = def.Hp;
            _curAtk = def.Atk;
            _curDef = def.Def;
            _resurrectionShield = def.ResurrectionShield;
        }

        // IAttackable
        public void ReceiveDamage(int amount) => _curHp = Math.Max(0, _curHp - amount);
        public bool IsDefeated() => _curHp <= 0;

        public void Heal(int amount)
        {
            if (amount <= 0) return;
            _curHp = Math.Min(_def.Hp, _curHp + amount);
        }

        public void AddAttack(int amount) => _curAtk = Math.Max(0, _curAtk + amount);
        public void ReduceAttack(int amount) => _curAtk = Math.Max(0, _curAtk - amount);
        public void AddDefense(int amount) => _curDef = Math.Max(0, _curDef + amount);
        public void Tap() => _tapped = true;
        public void Untap() => _tapped = false;
        public void Stun() => _stunned = true;
        public void ClearStun() => _stunned = false;
        public void ActivateForceTaunt() => _forceTauntActive = true;
        public void ClearForceTaunt() => _forceTauntActive = false;
        public void SetStatus(StatusEffect effect, int turns)
        {
            _status = effect;
            _statusTurns = Math.Max(0, turns);
        }
        public void Destroy() => _curHp = 0;
        public void ResetForTurn()
        {
            Untap();
            ClearStun();
        }
    }

    sealed class HeroCard : Card
    {
        public HeroCard(CardDef def) : base(def) { }
    }

    sealed class SpellCard : Card
    {
        public SpellCard(CardDef def) : base(def) { }
    }

    sealed class TrapCard : Card
    {
        public TrapCard(CardDef def) : base(def) { }
    }

    static class RuntimeCardFactory
    {
        public static Card Create(CardDef def)
        {
            switch (def.Type)
            {
                case CardType.Hero: return new HeroCard(def);
                case CardType.Spell: return new SpellCard(def);
                case CardType.Trap: return new TrapCard(def);
                default: throw new InvalidOperationException($"Unsupported card type: {def.Type}");
            }
        }
    }

    // ══════════════════════════════════════════════════════════════
    //  CHARACTER / ENEMY DEFINITIONS
    // ══════════════════════════════════════════════════════════════
    class CharDef
    {
        public string Key { get; init; }
        public string Name { get; init; }
        public string Emoji { get; init; }
        public ConsoleColor Color { get; init; }
        public int Hp { get; init; }
        public string Passive { get; init; }
        public string PassiveDesc { get; init; }
        public string[] DeckIds { get; init; }
        public string[] DeckTags { get; init; }
        public string Intro { get; init; }
        public string Class { get; init; }
        public string Quote { get; init; }
        public string SignatureSpell { get; init; }
        public string Difficulty { get; init; }
    }

    class EnemyDef
    {
        public string Key { get; init; }
        public string Name { get; init; }
        public string Emoji { get; init; }
        public ConsoleColor Color { get; init; }
        public int Hp { get; init; }
        public string Passive { get; init; }
        public string PassiveDesc { get; init; }
        public string[] DeckIds { get; init; }
        public string[] DeckTags { get; init; }
        public string Desc { get; init; }
        public string Class { get; init; }
        public string SignatureSpell { get; init; }
        public string Difficulty { get; init; }
    }

    // ══════════════════════════════════════════════════════════════
    //  GAME STATE
    // ══════════════════════════════════════════════════════════════
    class GameState
    {
        public string PlayerName { get; private set; }
        public int PlayerHp { get; private set; }
        public int PlayerMaxHp { get; private set; }
        public int PlayerMana { get; private set; }
        public int PlayerMaxMana { get; private set; }
        public int EnemyHp { get; private set; }
        public int EnemyMaxHp { get; private set; }
        public int EnemyMana { get; private set; }
        public int EnemyMaxMana { get; private set; }
        public List<Card> PlayerDeck { get; }
        public List<Card> EnemyDeck { get; }
        public List<Card> PlayerHand { get; } = new List<Card>();
        public List<Card> EnemyHand { get; } = new List<Card>();
        public List<Card> PlayerField { get; } = new List<Card>();
        public List<Card> EnemyField { get; } = new List<Card>();
        public int Turn { get; private set; } = 1;
        public GamePhase Phase { get; private set; } = GamePhase.Draw;
        public bool PlotArmor { get; private set; }
        public bool ResurrectionUsed { get; private set; }
        public bool GameOver { get; private set; }
        public bool PlayerWon { get; private set; }
        public int TotalDmgDealt { get; private set; }
        public List<(string msg, ConsoleColor color)> Log { get; } = new List<(string, ConsoleColor)>();

        public GameState(string playerName, int playerHp, int enemyHp, List<Card> playerDeck, List<Card> enemyDeck)
        {
            PlayerName = string.IsNullOrWhiteSpace(playerName) ? "Adventurer" : playerName;
            PlayerHp = playerHp;
            PlayerMaxHp = playerHp;
            EnemyHp = enemyHp;
            EnemyMaxHp = enemyHp;
            PlayerDeck = playerDeck ?? new List<Card>();
            EnemyDeck = enemyDeck ?? new List<Card>();
        }

        public void SetPhase(GamePhase phase) => Phase = phase;
        public void StartTurn(int turn)
        {
            Turn = Math.Max(1, turn);
            PlayerMaxMana = Math.Min(10, Turn);
            PlayerMana = PlayerMaxMana;
            EnemyMaxMana = Math.Min(10, Turn);
            EnemyMana = EnemyMaxMana;
        }
        public void AdvanceTurn() => Turn++;
        public void SpendPlayerMana(int amount) => PlayerMana = Math.Max(0, PlayerMana - amount);
        public void RestorePlayerMana(int amount) => PlayerMana = Math.Min(PlayerMaxMana, PlayerMana + amount);
        public void SpendEnemyMana(int amount) => EnemyMana = Math.Max(0, EnemyMana - amount);
        public void RestoreEnemyMana(int amount) => EnemyMana = Math.Min(EnemyMaxMana, EnemyMana + amount);
        public void HealPlayer(int amount) => PlayerHp = Math.Min(PlayerMaxHp, PlayerHp + Math.Max(0, amount));
        public void DamagePlayer(int amount) => PlayerHp = Math.Max(0, PlayerHp - Math.Max(0, amount));
        public void SetPlayerHp(int amount) => PlayerHp = Math.Max(0, Math.Min(PlayerMaxHp, amount));
        public void HealEnemy(int amount) => EnemyHp = Math.Min(EnemyMaxHp, EnemyHp + Math.Max(0, amount));
        public void DamageEnemy(int amount) => EnemyHp = Math.Max(0, EnemyHp - Math.Max(0, amount));
        public void AddTotalDamage(int amount) => TotalDmgDealt += Math.Max(0, amount);
        public void EnablePlotArmor() => PlotArmor = true;
        public bool ConsumePlotArmor()
        {
            if (!PlotArmor) return false;
            PlotArmor = false;
            return true;
        }
        public bool CanUseResurrection() => !ResurrectionUsed;
        public void MarkResurrectionUsed() => ResurrectionUsed = true;
        public void ResetBattleFlags()
        {
            PlotArmor = false;
            ResurrectionUsed = false;
            GameOver = false;
            PlayerWon = false;
            TotalDmgDealt = 0;
            Phase = GamePhase.Draw;
            Turn = 1;
        }
        public void EndGame(bool playerWon)
        {
            GameOver = true;
            PlayerWon = playerWon;
        }
        public void AddLog(string msg, ConsoleColor color)
        {
            Log.Insert(0, (msg, color));
            if (Log.Count > 20) Log.RemoveAt(Log.Count - 1);
        }
    }

    // ══════════════════════════════════════════════════════════════
    //  FILE MANAGER  — reads card DB, saves / loads binder
    // ══════════════════════════════════════════════════════════════
    class FileManager
    {
        private readonly string _cardDbPath;
        private readonly string _binderPath;

        public FileManager(string cardDbPath = "cards.txt", string binderPath = "binder.txt")
        {
            _cardDbPath = cardDbPath;
            _binderPath = binderPath;
        }

        // ── Load card definitions from flat text file ──
        // Format per line: id|name|type|cost|atk|def|hp|rarity|char|tags|effect
        public List<CardDef> LoadCardDatabase(List<CardDef> fallback)
        {
            if (!File.Exists(_cardDbPath))
            {
                UI.WriteLine($"  [INFO] '{_cardDbPath}' not found — using built-in card data.", ConsoleColor.DarkYellow);
                return fallback;
            }

            var result = new List<CardDef>();
            int lineNum = 0;
            try
            {
                foreach (string raw in File.ReadAllLines(_cardDbPath))
                {
                    lineNum++;
                    string line = raw.Trim();
                    if (string.IsNullOrEmpty(line) || line.StartsWith("#")) continue;

                    try
                    {
                        string[] parts = line.Split('|');
                        if (parts.Length < 11)
                            throw new FormatException($"Expected 11 fields, got {parts.Length}");

                        var def = new CardDef
                        {
                            Id = parts[0].Trim(),
                            Name = parts[1].Trim(),
                            Type = ParseEnum<CardType>(parts[2].Trim()),
                            Cost = ParseInt(parts[3], lineNum, "Cost"),
                            Atk = ParseInt(parts[4], lineNum, "Atk"),
                            Def = ParseInt(parts[5], lineNum, "Def"),
                            Hp = ParseInt(parts[6], lineNum, "Hp"),
                            Rarity = ParseEnum<Rarity>(parts[7].Trim()),
                            Char = parts[8].Trim(),
                            Tags = parts[9].Trim().Length > 0
                                        ? parts[9].Trim().Split(',').Select(t => t.Trim()).ToList()
                                        : new List<string>(),
                            Effect = parts[10].Trim(),
                        };
                        result.Add(def);
                    }
                    catch (Exception ex)
                    {
                        UI.WriteLine($"  [WARN] Skipping line {lineNum}: {ex.Message}", ConsoleColor.DarkYellow);
                    }
                }
            }
            catch (Exception ex)
            {
                UI.WriteLine($"  [ERROR] Could not read '{_cardDbPath}': {ex.Message}", ConsoleColor.Red);
                return fallback;
            }

            if (result.Count == 0)
            {
                UI.WriteLine("  [WARN] File had no valid cards — using built-in data.", ConsoleColor.DarkYellow);
                return fallback;
            }

            UI.WriteLine($"  [INFO] Loaded {result.Count} cards from '{_cardDbPath}'.", ConsoleColor.DarkGreen);
            return result;
        }

        // ── Save pulled card IDs to binder file ──
        public void SaveBinder(List<string> pulledIds)
        {
            try
            {
                File.WriteAllLines(_binderPath, pulledIds);
            }
            catch (Exception ex)
            {
                UI.WriteLine($"  [ERROR] Could not save binder: {ex.Message}", ConsoleColor.Red);
            }
        }

        public bool HasBinderSave() => File.Exists(_binderPath);

        public bool ResetBinder()
        {
            if (!File.Exists(_binderPath)) return false;

            try
            {
                File.Delete(_binderPath);
                return true;
            }
            catch (Exception ex)
            {
                UI.WriteLine($"  [ERROR] Could not delete binder save: {ex.Message}", ConsoleColor.Red);
                return false;
            }
        }

        // ── Load previously pulled card IDs ──
        public List<string> LoadBinder()
        {
            if (!File.Exists(_binderPath)) return new List<string>();
            try
            {
                return File.ReadAllLines(_binderPath)
                           .Select(l => l.Trim())
                           .Where(l => l.Length > 0)
                           .Distinct()
                           .ToList();
            }
            catch (Exception ex)
            {
                UI.WriteLine($"  [ERROR] Could not load binder: {ex.Message}", ConsoleColor.Red);
                return new List<string>();
            }
        }

        // ── Helpers ──
        private static T ParseEnum<T>(string s) where T : struct =>
            (T)Enum.Parse(typeof(T), s, ignoreCase: true);

        private static int ParseInt(string s, int line, string field)
        {
            if (!int.TryParse(s.Trim(), out int v))
                throw new FormatException($"Field '{field}' is not a number ('{s}')");
            return v;
        }
    }

    // ══════════════════════════════════════════════════════════════
    //  BINDER  — tracks the player's card collection
    // ══════════════════════════════════════════════════════════════
    class Binder : IDisplayable
    {
        private readonly List<CardDef> _allCards;
        private readonly List<string> _pulledIds;   // IDs of every card ever pulled
        private readonly FileManager _fileManager;

        public IReadOnlyList<string> PulledIds => _pulledIds.AsReadOnly();
        public IReadOnlyList<CardDef> AllCards => _allCards.AsReadOnly();

        public Binder(List<CardDef> allCards, FileManager fileManager)
        {
            _allCards = allCards;
            _fileManager = fileManager;
            _pulledIds = fileManager.LoadBinder();
        }

        public bool HasPulled(string id) => _pulledIds.Contains(id);
        public int TotalPulled => _pulledIds.Count;

        public void AddPulled(IEnumerable<string> ids)
        {
            foreach (var id in ids)
                if (!_pulledIds.Contains(id))
                    _pulledIds.Add(id);
            _fileManager.SaveBinder(_pulledIds);
        }

        public bool ResetProgress()
        {
            if (!_fileManager.HasBinderSave() && _pulledIds.Count == 0)
                return false;

            if (_fileManager.HasBinderSave() && !_fileManager.ResetBinder())
                return false;

            _pulledIds.Clear();
            return true;
        }

        // IDisplayable — full ASCII binder grid
        public void Display()
        {
            Console.Clear();
            BinderPrinter.Print(_allCards, _pulledIds);
        }

        public List<CardDef> GetPulledCards() =>
            _allCards.Where(c => _pulledIds.Contains(c.Id)).ToList();
    }

    // ══════════════════════════════════════════════════════════════
    //  PULL MECHANICS  — gacha: randomly pick exactly 5 cards
    // ══════════════════════════════════════════════════════════════
    class PullMechanics
    {
        private static readonly Random _rng = new Random();
        private readonly List<CardDef> _pool;   // only player-usable cards

        public PullMechanics(List<CardDef> allCards)
        {
            // Only include cards the player can actually play (not enemy-only)
            _pool = allCards.Where(c => IsPlayerCard(c.Id)).ToList();
        }

        private static bool IsPlayerCard(string id)
        {
            string[] enemyPrefixes = { "bld", "hns", "syl", "wlb", "vnr", "dk" };
            return !enemyPrefixes.Any(p => id.StartsWith(p));
        }

        // Returns exactly 5 randomly selected cards from the pool
        public List<CardDef> Pull()
        {
            if (_pool.Count == 0) return new List<CardDef>();

            // Weighted by rarity: SSR=1, SR=3, R=6, U=10, C=15
            var weighted = new List<CardDef>();
            foreach (var c in _pool)
            {
                int weight = c.Rarity switch
                {
                    Rarity.SSR => 1,
                    Rarity.SR => 3,
                    Rarity.R => 6,
                    Rarity.U => 10,
                    _ => 15,
                };
                for (int i = 0; i < weight; i++) weighted.Add(c);
            }

            var pulled = new List<CardDef>();
            while (pulled.Count < 5)
            {
                int idx = _rng.Next(weighted.Count);
                var card = weighted[idx];
                // Avoid duplicate names in one pull
                if (!pulled.Any(p => p.Id == card.Id))
                    pulled.Add(card);
            }
            return pulled;
        }
    }

    // ══════════════════════════════════════════════════════════════
    //  TYPE ADVANTAGE SERVICE
    //  Fire > Nature > Water > Fire
    //  Holy > Demon/Undead  |  Explosion > all  |  Dark > Holy
    // ══════════════════════════════════════════════════════════════
    class TypeAdvantageService
    {
        // Event fired when a type advantage is calculated
        public event Action<string, string, double> OnTypeAdvantageCalculated;

        // Returns damage multiplier for attacker tags vs defender tags
        public double GetMultiplier(IEnumerable<string> attackerTags, IEnumerable<string> defenderTags)
        {
            var aTags = attackerTags.ToList();
            var dTags = defenderTags.ToList();

            double multiplier = 1.0;
            string reason = "neutral";

            // Holy vs Undead / Demon → super effective
            if (aTags.Contains("Holy") && (dTags.Contains("Undead") || dTags.Contains("Demon")))
            { multiplier = 1.5; reason = "Holy vs Undead/Demon"; }

            // Undead / Demon vs Holy → not very effective
            else if ((aTags.Contains("Undead") || aTags.Contains("Demon")) && dTags.Contains("Holy"))
            { multiplier = 0.75; reason = "Demon vs Holy"; }

            // Explosion vs everything → slightly boosted
            else if (aTags.Contains("Explosion"))
            { multiplier = 1.2; reason = "Explosion bonus"; }

            // Luck → small bonus
            else if (aTags.Contains("Luck"))
            { multiplier = 1.1; reason = "Luck bonus"; }

            if (multiplier != 1.0)
                OnTypeAdvantageCalculated?.Invoke(reason, $"{multiplier:0.##}x", multiplier);

            return multiplier;
        }
    }

    // ══════════════════════════════════════════════════════════════
    //  CARD PRINTER  — ASCII card boxes
    // ══════════════════════════════════════════════════════════════
    static class CardPrinter
    {
        private const int CardWidth = 28;

        public static void PrintCard(CardDef c, int number = -1)
        {
            string top = "┌" + new string('─', CardWidth - 2) + "┐";
            string bottom = "└" + new string('─', CardWidth - 2) + "┘";
            string div = "├" + new string('─', CardWidth - 2) + "┤";

            ConsoleColor frameColor = RarityColor(c.Rarity);
            ConsoleColor typeColor = TypeColor(c.Type);

            UI.WriteLine("  " + top, frameColor);
            if (number > 0)
                PrintRow($"  #{number}  [{RarityStr(c.Rarity)}]  {c.Type}", frameColor, typeColor);
            else
                PrintRow($"  [{RarityStr(c.Rarity)}]  {c.Type}", frameColor, typeColor);
            UI.WriteLine("  " + div, frameColor);
            PrintRow($"  {Truncate(c.Name, CardWidth - 4)}", frameColor, ConsoleColor.White);
            if (c.Type == CardType.Hero)
            {
                PrintRow($"  ATK:{c.Atk}  DEF:{c.Def}  HP:{c.Hp}  Cost:{c.Cost}", frameColor, ConsoleColor.Cyan);
            }
            else
            {
                PrintRow($"  Cost: {c.Cost}  Type: {c.Type}", frameColor, ConsoleColor.Cyan);
            }
            if (c.Tags.Count > 0)
                PrintRow($"  Tags: {string.Join(", ", c.Tags)}", frameColor, ConsoleColor.DarkYellow);
            UI.WriteLine("  " + div, frameColor);

            // Effect text wrapped
            foreach (string line in WrapText(c.Effect, CardWidth - 4))
                PrintRow("  " + line, frameColor, ConsoleColor.Gray);

            UI.WriteLine("  " + bottom, frameColor);
        }

        private static void PrintRow(string content, ConsoleColor frame, ConsoleColor text)
        {
            string padded = content.PadRight(CardWidth - 1);
            if (padded.Length > CardWidth - 1) padded = padded.Substring(0, CardWidth - 1);
            UI.Write("  │", frame);
            UI.Write(padded, text);
            UI.WriteLine("│", frame);
        }

        private static IEnumerable<string> WrapText(string text, int width)
        {
            if (string.IsNullOrEmpty(text)) { yield return ""; yield break; }
            var words = text.Split(' ');
            string line = "";
            foreach (var w in words)
            {
                if ((line + " " + w).Trim().Length > width)
                {
                    yield return line;
                    line = w;
                }
                else line = (line + " " + w).Trim();
            }
            if (line.Length > 0) yield return line;
        }

        private static string Truncate(string s, int max) =>
            s.Length <= max ? s : s.Substring(0, max - 3) + "...";

        public static ConsoleColor RarityColor(Rarity r) => r switch
        {
            Rarity.SSR => ConsoleColor.Yellow,
            Rarity.SR => ConsoleColor.Magenta,
            Rarity.R => ConsoleColor.DarkYellow,
            Rarity.U => ConsoleColor.Cyan,
            _ => ConsoleColor.DarkGray,
        };

        public static ConsoleColor TypeColor(CardType t) => t switch
        {
            CardType.Hero => ConsoleColor.Magenta,
            CardType.Spell => ConsoleColor.Cyan,
            _ => ConsoleColor.Yellow,
        };

        public static string RarityStr(Rarity r) => r switch
        {
            Rarity.SSR => "✧✦✧",
            Rarity.SR => "✦✦",
            Rarity.R => "★",
            Rarity.U => "◆◆",
            _ => "◆",
        };
    }

    // ══════════════════════════════════════════════════════════════
    //  BINDER PRINTER  — ASCII binder grid
    // ══════════════════════════════════════════════════════════════
    static class BinderPrinter
    {
        public static void Print(IReadOnlyList<CardDef> allCards, IReadOnlyList<string> pulledIds)
        {
            Console.Clear();
            string topBar = "╔" + new string('═', 72) + "╗";
            string bottomBar = "╚" + new string('═', 72) + "╝";
            string divBar = "╠" + new string('═', 72) + "╣";

            UI.WriteLine(topBar, ConsoleColor.DarkMagenta);
            UI.WriteLine(CenterIn("✦  CARD BINDER  ✦", 74), ConsoleColor.Yellow);
            UI.WriteLine(CenterIn($"Collected: {pulledIds.Count} / {allCards.Count}", 74), ConsoleColor.DarkGray);
            UI.WriteLine(divBar, ConsoleColor.DarkMagenta);

            // Header row
            UI.Write("║ ", ConsoleColor.DarkMagenta);
            UI.Write($"{"#",-4}", ConsoleColor.DarkGray);
            UI.Write($"{"NAME",-24}", ConsoleColor.White);
            UI.Write($"{"TYPE",-8}", ConsoleColor.DarkGray);
            UI.Write($"{"RARITY",-8}", ConsoleColor.DarkGray);
            UI.Write($"{"STATUS",-10}", ConsoleColor.DarkGray);
            UI.WriteLine(" ║", ConsoleColor.DarkMagenta);
            UI.WriteLine("╠" + new string('─', 72) + "╣", ConsoleColor.DarkMagenta);

            int num = 1;
            foreach (var c in allCards)
            {
                bool pulled = pulledIds.Contains(c.Id);
                ConsoleColor nameColor = pulled ? ConsoleColor.White : ConsoleColor.DarkGray;
                ConsoleColor statColor = pulled ? ConsoleColor.DarkGreen : ConsoleColor.DarkRed;
                string status = pulled ? "✔ OBTAINED" : "· · · · · ·";
                string displayName = pulled ? c.Name : new string('?', Math.Min(c.Name.Length, 10));

                UI.Write("║ ", ConsoleColor.DarkMagenta);
                UI.Write($"{num,-4}", ConsoleColor.DarkGray);
                UI.Write($"{displayName,-24}", nameColor);
                UI.Write($"{c.Type,-8}", pulled ? CardPrinter.TypeColor(c.Type) : ConsoleColor.DarkGray);
                UI.Write($"{(pulled ? CardPrinter.RarityStr(c.Rarity) : "?"),-8}", pulled ? CardPrinter.RarityColor(c.Rarity) : ConsoleColor.DarkGray);
                UI.Write($"{status,-10}", statColor);
                UI.WriteLine(" ║", ConsoleColor.DarkMagenta);
                num++;
            }

            UI.WriteLine(bottomBar, ConsoleColor.DarkMagenta);
        }

        private static string CenterIn(string s, int width)
        {
            int pad = Math.Max(0, (width - s.Length) / 2);
            return "║" + new string(' ', pad) + s + new string(' ', width - pad - s.Length - 2) + "║";
        }
    }

    // ══════════════════════════════════════════════════════════════
    //  ABSTRACT PLAYER  (base for UserPlayer and AIPlayer)
    // ══════════════════════════════════════════════════════════════
    abstract class Player : IAttackable
    {
        protected string _name;
        protected int _hp;
        protected int _maxHp;
        public string Name => _name;
        public int Hp => _hp;
        public int MaxHp => _maxHp;

        protected Player(string name, int hp)
        {
            _name = name;
            _hp = hp;
            _maxHp = hp;
        }

        // IAttackable
        public void ReceiveDamage(int amount) => _hp = Math.Max(0, _hp - amount);
        public bool IsDefeated() => _hp <= 0;

        // Polymorphic — each subclass chooses differently
        public abstract CardDef SelectCard(List<CardDef> availableCards);
    }

    // ── Human player ──
    class UserPlayer : Player
    {
        public UserPlayer(string name, int hp = 30) : base(name, hp) { }

        public override CardDef SelectCard(List<CardDef> availableCards)
        {
            if (availableCards.Count == 0) return null;
            while (true)
            {
                Console.WriteLine();
                UI.WriteLine("  Your available (pulled) cards:", ConsoleColor.DarkCyan);
                for (int i = 0; i < availableCards.Count; i++)
                {
                    var c = availableCards[i];
                    UI.Write($"    [{i + 1}] ", ConsoleColor.DarkGray);
                    UI.Write($"{c.Name,-26}", ConsoleColor.White);
                    if (c.Type == CardType.Hero)
                        UI.Write($"  ATK:{c.Atk} DEF:{c.Def} HP:{c.Hp}", ConsoleColor.Cyan);
                    UI.WriteLine($"  [{CardPrinter.RarityStr(c.Rarity)}]", CardPrinter.RarityColor(c.Rarity));
                }
                UI.Write("  Enter card number: ", ConsoleColor.DarkGray);
                string input = Console.ReadLine()?.Trim();
                if (int.TryParse(input, out int choice) && choice >= 1 && choice <= availableCards.Count)
                    return availableCards[choice - 1];
                UI.WriteLine("  ✘ Invalid choice. Please enter a valid number.", ConsoleColor.Red);
            }
        }
    }

    // ── AI player ──
    class AIPlayer : Player
    {
        private static readonly Random _rng = new Random();

        public AIPlayer(string name, int hp = 30) : base(name, hp) { }

        public override CardDef SelectCard(List<CardDef> availableCards)
        {
            if (availableCards.Count == 0) return null;
            // AI picks randomly for fairness
            return availableCards[_rng.Next(availableCards.Count)];
        }
    }

    // ══════════════════════════════════════════════════════════════
    //  BATTLE ENGINE
    // ══════════════════════════════════════════════════════════════
    class BattleEngine
    {
        // ── Events ──
        public event Action<Attack, int> OnNormalAttack;
        public event Action<Attack, int> OnSpecialAttack;
        public event Action<string, double> OnTypeAdvantage;
        public event Action<StatusEffect, int> OnSpecialDamage;
        public event Action<string, int, int> OnHpChanged;
        public event Action<bool> OnBattleEnd;       // true = player wins

        private static readonly Random _rng = new Random();
        private readonly TypeAdvantageService _typeService;
        private readonly GameState _g;
        private readonly CharDef _charDef;
        private readonly EnemyDef _enemyDef;
        public BattleEngine(GameState g, CharDef charDef, EnemyDef enemyDef,
                            TypeAdvantageService typeService)
        {
            _g = g;
            _charDef = charDef;
            _enemyDef = enemyDef;
            _typeService = typeService;

            // Subscribe type advantage service to its own event, relay to ours
            _typeService.OnTypeAdvantageCalculated += (reason, mult, _) =>
                OnTypeAdvantage?.Invoke(reason, double.Parse(mult.TrimEnd('x')));
        }

        // ── Draw phase setup ──
        public void StartDrawPhase()
        {
            _g.SetPhase(GamePhase.Draw);
            _g.StartTurn(_g.Turn);

            DrawCards(_g.PlayerHand, _g.PlayerDeck, 1);
            DrawCards(_g.EnemyHand, _g.EnemyDeck, 1);

            foreach (var h in _g.PlayerField)
            {
                h.ResetForTurn();
                if (h.Def.EndHeal > 0)
                {
                    _g.HealPlayer(h.Def.EndHeal);
                    AddLog($"{h.Def.Name}: healed {h.Def.EndHeal} HP.", ConsoleColor.Cyan);
                }
                if (h.Def.ManaDrain > 0 && _g.EnemyMana > 0)
                {
                    int d = Math.Min(h.Def.ManaDrain, _g.EnemyMana);
                    _g.SpendEnemyMana(d);
                    AddLog($"{h.Def.Name} drains {d} mana from enemy!", ConsoleColor.Cyan);
                }
                if (h.Def.HandSteal && _g.EnemyHand.Count > 0)
                {
                    int idx = _rng.Next(_g.EnemyHand.Count);
                    var stolen = _g.EnemyHand[idx];
                    _g.EnemyHand.RemoveAt(idx);
                    AddLog($"{h.Def.Name} steals {stolen.Def.Name} from enemy hand!", ConsoleColor.Cyan);
                }
            }
            foreach (var h in _g.EnemyField) h.ResetForTurn();
            ApplyCharPassiveTurnStart();
        }

        // ── Main phase: player plays cards ──
        public void PlayCardFromHand(int idx)
        {
            if (idx < 0 || idx >= _g.PlayerHand.Count) return;
            var card = _g.PlayerHand[idx];
            int costMod = CharSpellCostMod(card);
            int finalCost = Math.Max(0, card.Def.Cost + costMod);

            if (_g.PlayerMana < finalCost)
            {
                AddLog("Not enough mana! Useless, useless!", ConsoleColor.Red);
                return;
            }
            _g.SpendPlayerMana(finalCost);
            if (costMod < 0) AddLog($"{_charDef.Name}'s passive: -{Math.Abs(costMod)} mana discount!", ConsoleColor.Cyan);
            _g.PlayerHand.RemoveAt(idx);
            AddLog($"You play {card.Def.Name}!", ConsoleColor.White);

            bool megBonus = _charDef.Passive == "explosionObsessed" && card.Def.Tags.Contains("Explosion");
            if (megBonus)
            {
                AddLog("Megumin's Obsession: +2 Explosion damage!", ConsoleColor.Magenta);
                if (_enemyDef.Key == "wolbach")
                {
                    _g.EnemyField.ForEach(h => h.AddAttack(1));
                    AddLog("⚠ Wolbach's Dark Flames: enemy generals +1 ATK!", ConsoleColor.Red);
                }
            }

            switch (card.Def.Type)
            {
                case CardType.Hero:
                    if (_g.PlayerField.Count >= 5)
                    {
                        AddLog("Party is full! (max 5)", ConsoleColor.Red);
                        _g.PlayerHand.Insert(idx, card);
                        _g.RestorePlayerMana(finalCost);
                        return;
                    }
                    card.Tap();
                    _g.PlayerField.Add(card);
                    ApplyHeroEnter(card, isPlayer: true, megBonus: megBonus);
                    break;
                case CardType.Spell:
                    ApplySpell(card, _g.PlayerHand, _g.PlayerDeck, isPlayer: true, megBonus: megBonus);
                    break;
                case CardType.Trap:
                    ApplyTrap(card, isPlayer: true);
                    break;
            }
        }

        // ── Battle phase: player attacks ──
        public void DoDirectAttack(Card attacker)
        {
            attacker.Tap();

            if (attacker.Def.DrainOnAtk > 0)
            {
                int bd = ApplyBossDefense(attacker.Def.DrainOnAtk, "direct");
                _g.DamageEnemy(bd);
                _g.AddTotalDamage(bd);
                var atkObj = new Attack("drain", bd);
                OnNormalAttack?.Invoke(atkObj, bd);
                AddLog($"{attacker.Def.Name}: Drain Touch — {bd} direct to boss!", ConsoleColor.Yellow);
                FireHpChanged("Enemy", _g.EnemyHp, _g.EnemyMaxHp);
            }
            if (attacker.Def.DrainHeal > 0)
            {
                int extra = _charDef.Passive == "undeadResilience" ? 1 : 0;
                _g.HealPlayer(attacker.Def.DrainHeal + extra);
                AddLog($"{attacker.Def.Name}: Drain Touch healed {attacker.Def.DrainHeal + extra} HP!", ConsoleColor.Cyan);
                FireHpChanged("Player", _g.PlayerHp, _g.PlayerMaxHp);
            }

            // Type advantage on direct (attacker tags vs boss tags)
            double mult = _typeService.GetMultiplier(attacker.Def.Tags, new[] { _enemyDef.Passive });
            int dmg = (int)Math.Round(Math.Max(1, attacker.CurAtk - 1) * mult);
            int finalDmg = ApplyBossDefense(dmg, "direct");
            _g.DamageEnemy(finalDmg);
            _g.AddTotalDamage(finalDmg);

            LogAttackSequence(attacker, $"{_enemyDef.Name}", attacker.CurAtk, dmg, finalDmg, mult, pierce: false, direct: true);
            var atkEvent = new Attack("direct", finalDmg);
            OnNormalAttack?.Invoke(atkEvent, finalDmg);
            AddLog($"{attacker.Def.Name} attacks {_enemyDef.Emoji} {_enemyDef.Name} for {finalDmg}!" +
                   (mult > 1.0 ? $" (x{mult:0.##} type bonus!)" : ""), ConsoleColor.Yellow);
            FireHpChanged("Enemy", _g.EnemyHp, _g.EnemyMaxHp);
        }

        public void DoCreatureAttack(Card attacker, Card defender)
        {
            attacker.Tap();

            if (attacker.Def.DrainHeal > 0)
            {
                int extra = _charDef.Passive == "undeadResilience" ? 1 : 0;
                _g.HealPlayer(attacker.Def.DrainHeal + extra);
                AddLog($"{attacker.Def.Name}: Drain Touch healed {attacker.Def.DrainHeal + extra} HP!", ConsoleColor.Cyan);
                FireHpChanged("Player", _g.PlayerHp, _g.PlayerMaxHp);
            }
            if (attacker.Def.StealChance > 0 && _rng.NextDouble() < attacker.Def.StealChance)
            {
                int stolen = Math.Min(attacker.Def.StealAtk, defender.CurAtk);
                defender.ReduceAttack(stolen);
                attacker.AddAttack(stolen);
                AddLog($"Kazuma steals {stolen} ATK from {defender.Def.Name}!", ConsoleColor.Cyan);
            }

            bool pierce = attacker.Def.Tags.Contains("Pierce") || attacker.Def.PierceAtk;

            // Type advantage
            double mult = _typeService.GetMultiplier(attacker.Def.Tags, defender.Def.Tags);
            int rawDmg = pierce ? attacker.CurAtk : Math.Max(1, attacker.CurAtk - defender.CurDef);
            int dmg = (int)Math.Round(rawDmg * mult);

            LogAttackSequence(attacker, defender.Def.Name, attacker.CurAtk, rawDmg, dmg, mult, pierce, direct: false);
            defender.ReceiveDamage(dmg);
            var atkEvent = new Attack(pierce ? "pierce" : "normal", dmg);
            OnNormalAttack?.Invoke(atkEvent, dmg);
            AddLog($"{attacker.Def.Name}{(pierce ? " (Pierce)" : "")} hits {defender.Def.Name} for {dmg}!" +
                   (mult > 1.0 ? $" (x{mult:0.##} type!)" : ""), ConsoleColor.Yellow);

            if (attacker.Def.GramDestroy > 0 && !defender.IsDefeated() && defender.CurHp <= attacker.Def.GramDestroy)
            {
                AddLog($"Divine Sword Gram: {defender.Def.Name} destroyed!", ConsoleColor.Cyan);
                defender.Destroy();
            }
            if (_enemyDef.Key == "beldia" && attacker.CurAtk < 4 && _rng.NextDouble() < 0.5)
            {
                AddLog($"Beldia's Headless Charge: {attacker.Def.Name} is destroyed!", ConsoleColor.Red);
                attacker.Destroy();
            }
            if (defender.Def.EnrageAtk > 0 && !defender.IsDefeated())
            {
                defender.AddAttack(defender.Def.EnrageAtk);
                AddLog($"{defender.Def.Name} enrages! +{defender.Def.EnrageAtk} ATK!", ConsoleColor.Red);
            }
            if (defender.Def.HolyDestroy && attacker.Def.Tags.Intersect(new[] { "Demon", "Undead" }).Any() && !defender.IsDefeated())
            {
                AddLog($"{defender.Def.Name}'s Holy aura destroys {attacker.Def.Name}!", ConsoleColor.Yellow);
                attacker.Destroy();
            }
            _g.AddTotalDamage(dmg);
            CleanFields();
        }

        // ── Enemy AI turn ──
        public void RunEnemyTurn()
        {
            _g.SetPhase(GamePhase.Enemy);
            AddLog($"--- {_enemyDef.Emoji} {_enemyDef.Name}'s turn ---", ConsoleColor.DarkYellow);
            ApplyBossPassive();

            // Play cards (smarter: prefers healing when low HP)
            int played = 0;
            while (_g.EnemyMana > 0 && _g.EnemyHand.Count > 0 && _g.EnemyField.Count < 5 && played < 2)
            {
                var affordable = _g.EnemyHand.Where(c => c.Def.Cost <= _g.EnemyMana).ToList();
                if (!affordable.Any()) break;

                // Prefer healing card when HP < 40%; else highest-cost
                Card card = _g.EnemyHp < _g.EnemyMaxHp * 0.4
                    ? (affordable.FirstOrDefault(c => c.Def.EnemyHeal > 0 || c.Def.Heal > 0) ?? affordable.OrderByDescending(c => c.Def.Cost).First())
                    : affordable.OrderByDescending(c => c.Def.Cost).First();

                _g.SpendEnemyMana(card.Def.Cost);
                _g.EnemyHand.Remove(card);
                AddLog($"Enemy plays {card.Def.Name}!", ConsoleColor.DarkYellow);

                if (card.Def.Type == CardType.Hero) { card.Tap(); _g.EnemyField.Add(card); ApplyHeroEnter(card, isPlayer: false); }
                else if (card.Def.Type == CardType.Spell) ApplySpell(card, _g.EnemyHand, _g.EnemyDeck, isPlayer: false);
                else if (card.Def.Type == CardType.Trap) ApplyTrap(card, isPlayer: false);

                played++;
                CheckWin(); if (_g.GameOver) return;
            }

            // AI attacks
            var attackers = _g.EnemyField.Where(h => !h.Tapped && !h.Stunned).ToList();
            foreach (var atk in attackers)
            {
                atk.Tap();
                var forcedTaunt = _g.PlayerField.FirstOrDefault(h => h.ForceTauntActive);
                var tauntTargets = _g.PlayerField.Where(h => h.Def.Tags.Contains("Taunt")).ToList();
                // Smarter: target lowest HP non-taunt or taunt
                var target = forcedTaunt
                          ?? tauntTargets.FirstOrDefault()
                          ?? _g.PlayerField.OrderBy(h => h.CurHp).FirstOrDefault();

                if (target != null)
                {
                    if (target.ForceTauntActive) target.ClearForceTaunt();

                    double mult = _typeService.GetMultiplier(atk.Def.Tags, target.Def.Tags);
                    int rawD = Math.Max(1, atk.CurAtk - target.CurDef);
                    int dmg = (int)Math.Round(rawD * mult);

                    if (target.Def.MinDmgThreshold > 0 && rawD < target.Def.MinDmgThreshold)
                    { AddLog($"{target.Def.Name} laughs off the weak hit!", ConsoleColor.Cyan); dmg = 0; }
                    if (target.Def.IronWall > 0 && atk.CurAtk <= target.Def.IronWall)
                    { AddLog($"{target.Def.Name}'s Iron Wall: {atk.Def.Name} deals 0!", ConsoleColor.Cyan); dmg = 0; }
                    if (target.Def.HolyDestroy && atk.Def.Tags.Intersect(new[] { "Demon", "Undead" }).Any())
                    {
                        AddLog($"{target.Def.Name}'s Holy aura destroys {atk.Def.Name}!", ConsoleColor.Yellow);
                        atk.Destroy();
                        _g.EnemyField.RemoveAll(h => h.CurHp <= 0);
                        continue;
                    }

                    LogAttackSequence(atk, target.Def.Name, atk.CurAtk, rawD, dmg, mult, pierce: false, direct: false);
                    target.ReceiveDamage(dmg);
                    var atkEvent = new Attack("normal", dmg);
                    OnNormalAttack?.Invoke(atkEvent, dmg);
                    AddLog($"{atk.Def.Name} attacks {target.Def.Name} for {dmg}!" +
                           (mult > 1.0 ? $" (x{mult:0.##} type!)" : ""), ConsoleColor.Red);
                    FireHpChanged("Player field", target.CurHp, target.Def.Hp);
                    if (target.Def.EnrageAtk > 0 && !target.IsDefeated()) target.AddAttack(target.Def.EnrageAtk);
                    _g.PlayerField.RemoveAll(h => h.IsDefeated());
                }
                else
                {
                    // Direct to player
                    int dmg = atk.CurAtk;
                    if (_charDef.Passive == "ironBody")
                    { dmg = Math.Max(0, dmg - 2); AddLog("Darkness's Iron Body: reduced damage by 2!", ConsoleColor.Cyan); }
                    if (_g.ConsumePlotArmor()) { AddLog("Plot Armor saves you!", ConsoleColor.Cyan); continue; }
                    if (_charDef.Passive == "luckDraw" && _rng.NextDouble() < 0.25)
                    { AddLog("Kazuma's Luck: dodge! Attack missed!", ConsoleColor.Green); continue; }

                    var erisCard = _g.PlayerField.FirstOrDefault(h => h.ResurrectionShield);
                    bool canRes = (_charDef.Passive == "divineGrace" && !_g.ResurrectionUsed)
                                || (erisCard != null && !_g.ResurrectionUsed);
                    if (_g.PlayerHp - dmg <= 0 && canRes)
                    {
                        if (_charDef.Passive != "divineGrace") _g.MarkResurrectionUsed();
                        _g.SetPlayerHp(8);
                        AddLog($"Eris's blessing: Resurrection! HP restored to {_g.PlayerHp}!", ConsoleColor.Yellow);
                        FireHpChanged("Player", _g.PlayerHp, _g.PlayerMaxHp);
                        continue;
                    }

                    _g.DamagePlayer(dmg);
                    LogAttackSequence(atk, _g.PlayerName, atk.CurAtk, atk.CurAtk, dmg, 1.0, pierce: false, direct: true);
                    var atkEvent = new Attack("direct", dmg);
                    OnNormalAttack?.Invoke(atkEvent, dmg);
                    AddLog($"{atk.Def.Name} strikes you for {dmg}! HP: {_g.PlayerHp}", ConsoleColor.Red);
                    FireHpChanged("Player", _g.PlayerHp, _g.PlayerMaxHp);
                }

                if (atk.Def.DirectOnAtk > 0)
                {
                    _g.DamagePlayer(atk.Def.DirectOnAtk);
                    var spAtk = new Attack("special", atk.Def.DirectOnAtk, isSpecial: true);
                    OnSpecialAttack?.Invoke(spAtk, atk.Def.DirectOnAtk);
                    AddLog($"{atk.Def.Name}: Dark Bolt — {atk.Def.DirectOnAtk} direct!", ConsoleColor.Red);
                    FireHpChanged("Player", _g.PlayerHp, _g.PlayerMaxHp);
                }

                CheckWin(); if (_g.GameOver) return;
            }

            // Poison tick
            _g.EnemyField.Where(h => h.Def.PoisonTick > 0).ToList().ForEach(h =>
            {
                _g.DamagePlayer(h.Def.PoisonTick);
                OnSpecialDamage?.Invoke(StatusEffect.Poisoned, h.Def.PoisonTick);
                AddLog($"{h.Def.Name}: poison deals {h.Def.PoisonTick} HP! ({_g.PlayerHp} HP)", ConsoleColor.Red);
                FireHpChanged("Player", _g.PlayerHp, _g.PlayerMaxHp);
            });

            CleanFields();
            CheckWin();
        }

        public void CheckWin()
        {
            if (_g.EnemyHp <= 0 && !_g.GameOver)
            {
                _g.EndGame(true);
                OnBattleEnd?.Invoke(true);
            }
            else if (_g.PlayerHp <= 0 && !_g.GameOver)
            {
                _g.EndGame(false);
                OnBattleEnd?.Invoke(false);
            }
        }

        // ─────────────────────────────────────────
        //  PRIVATE HELPERS
        // ─────────────────────────────────────────
        private void FireHpChanged(string who, int cur, int max) =>
            OnHpChanged?.Invoke(who, cur, max);

        private void LogAttackSequence(Card attacker, string targetName, int baseAtk, int rawDamage, int finalDamage, double multiplier, bool pierce, bool direct)
        {
            string mode = direct ? "direct attack" : pierce ? "piercing strike" : "attack";
            AddLog($"{attacker.Def.Name} launches a {mode} on {targetName}.", ConsoleColor.White);
            AddLog($"  Base ATK {baseAtk} -> raw damage {rawDamage} -> final damage {finalDamage}", ConsoleColor.DarkGray);
            if (multiplier > 1.0)
                AddLog($"  Type advantage triggered: x{multiplier:0.##} damage!", ConsoleColor.DarkYellow);
            else if (multiplier < 1.0)
                AddLog($"  Resistance reduced the damage to x{multiplier:0.##}.", ConsoleColor.DarkYellow);
        }

        private void LogSpellResolution(string caster, string spellName, string target, int damage, int heal, StatusEffect effect, bool playerSide)
        {
            AddLog($"{caster} casts {spellName} targeting {target}!", playerSide ? ConsoleColor.Cyan : ConsoleColor.Red);
            if (damage > 0)
                AddLog($"  Spell impact: {damage} damage.", ConsoleColor.Yellow);
            if (heal > 0)
                AddLog($"  Recovery effect: {heal} HP restored.", ConsoleColor.Green);
            if (effect != StatusEffect.None)
                AddLog($"  Status applied: {effect}.", ConsoleColor.Magenta);
        }

        private void ApplyCharPassiveTurnStart()
        {
            switch (_charDef.Passive)
            {
                case "luckDraw":
                    DrawCards(_g.PlayerHand, _g.PlayerDeck, 1);
                    AddLog("Kazuma's Luck: drew an extra card!", ConsoleColor.Green);
                    break;
                case "sacredAura":
                    if (_g.PlayerHp < _g.PlayerMaxHp)
                    {
                        _g.HealPlayer(1);
                        AddLog($"Aqua's Sacred Aura: healed 1 HP. ({_g.PlayerHp}/{_g.PlayerMaxHp})", ConsoleColor.Cyan);
                        FireHpChanged("Player", _g.PlayerHp, _g.PlayerMaxHp);
                    }
                    break;
                case "divineGrace":
                    if (_g.Turn % 2 == 1)
                        AddLog("Eris's Grace: spells cost 1 less this turn!", ConsoleColor.Yellow);
                    break;
                case "thiefInstinct":
                    if (_g.EnemyHand.Count > 0)
                    {
                        DrawCards(_g.PlayerHand, _g.PlayerDeck, 1);
                        AddLog("Chris's Thief Instinct: drew 1 extra card after scouting the enemy.", ConsoleColor.Green);
                    }
                    break;
                case "swordSaint":
                    if (_g.PlayerField.Any())
                    {
                        var lead = _g.PlayerField.OrderByDescending(h => h.CurAtk).First();
                        lead.AddAttack(1);
                        AddLog($"Mitsurugi's Sword Saint aura: {lead.Def.Name} gains +1 ATK.", ConsoleColor.Cyan);
                    }
                    break;
                case "dramaticNarration":
                    AddLog("Arue narrates the battlefield. Fire spells cost 1 less this turn.", ConsoleColor.Magenta);
                    break;
            }
        }

        private int CharSpellCostMod(Card card)
        {
            if (_charDef.Passive == "sacredAura" && card.Def.Tags.Contains("Holy")) return -1;
            if (_charDef.Passive == "divineGrace" && card.Def.Type == CardType.Spell && _g.Turn % 2 == 1) return -1;
            if (_charDef.Passive == "dramaticNarration" && card.Def.Type == CardType.Spell && card.Def.Tags.Contains("Explosion")) return -1;
            return 0;
        }

        private void ApplyBossPassive()
        {
            switch (_enemyDef.Passive)
            {
                case "darkDomination":
                    if (_g.Turn % 2 == 1)
                    {
                        _g.EnemyField.ForEach(h => h.AddAttack(1));
                        if (_g.EnemyField.Any())
                            AddLog("Demon King's Dark Domination: all generals +1 ATK!", ConsoleColor.Red);
                    }
                    break;
                case "toxicAura":
                    int tox = _g.PlayerField.Count;
                    if (tox > 0)
                    {
                        _g.DamagePlayer(tox);
                        OnSpecialDamage?.Invoke(StatusEffect.Poisoned, tox);
                        AddLog($"Hans's Toxic Aura: party takes {tox} poison damage! ({_g.PlayerHp} HP)", ConsoleColor.Red);
                        FireHpChanged("Player", _g.PlayerHp, _g.PlayerMaxHp);
                    }
                    break;
                case "foresightMastery":
                    _g.EnemyField.Where(h => h.Def.Tags.Contains("Demon")).ToList().ForEach(h =>
                    {
                        int bonus = _g.PlayerHand.Count / 3;
                        if (bonus > 0)
                        {
                            h.AddAttack(bonus);
                            AddLog($"Vanir's Foresight: {h.Def.Name} +{bonus} ATK!", ConsoleColor.Red);
                        }
                    });
                    break;
                case "reginaAuthority":
                    if (_g.Turn % 2 == 0)
                    {
                        _g.HealEnemy(2);
                        AddLog("Serena invokes Regina's authority and restores 2 HP.", ConsoleColor.Red);
                        FireHpChanged("Enemy", _g.EnemyHp, _g.EnemyMaxHp);
                    }
                    break;
                case "annihilationCore":
                    if (_g.Turn % 2 == 0)
                    {
                        _g.DamagePlayer(2);
                        OnSpecialDamage?.Invoke(StatusEffect.Weakened, 2);
                        AddLog("The Destroyer's core cannon blasts you for 2 direct damage!", ConsoleColor.Red);
                        FireHpChanged("Player", _g.PlayerHp, _g.PlayerMaxHp);
                    }
                    break;
                case "winterCurse":
                    var frozen = _g.PlayerField.FirstOrDefault(h => !h.Stunned);
                    if (frozen != null)
                    {
                        frozen.Stun();
                        AddLog($"Hoost's winter curse freezes {frozen.Def.Name} before battle.", ConsoleColor.Cyan);
                    }
                    break;
                case "jealousFlame":
                    if (_g.PlayerField.Any())
                    {
                        _g.PlayerField.ForEach(h => h.ReceiveDamage(1));
                        AddLog("Arnes spreads jealous flames across your field for 1 damage each!", ConsoleColor.Red);
                        CleanFields();
                    }
                    break;
            }
        }

        private int ApplyBossDefense(int dmg, string type)
        {
            if (_enemyDef.Key == "sylvia" && (type == "spell" || type == "explosion") && _rng.NextDouble() < 0.5)
            {
                _g.HealEnemy(2);
                AddLog("Sylvia's Absorption: spell absorbed! She healed 2 HP!", ConsoleColor.Red);
                return 0;
            }
            if (_enemyDef.Key == "demonking" && type == "instakill") return 0;

            int armor = _enemyDef.Difficulty.Contains("Nightmare") ? 3
                     : _enemyDef.Difficulty.Contains("Boss") || _enemyDef.Difficulty.Contains("Hard") ? 2
                     : _enemyDef.Difficulty.Contains("Normal") ? 1
                     : 0;

            if (type == "explosion") armor = Math.Max(0, armor - 1);
            if (dmg <= 0) return 0;

            int reduced = Math.Max(1, dmg - armor);
            if (reduced < dmg)
                AddLog($"{_enemyDef.Name}'s boss armor reduces the hit by {dmg - reduced}.", ConsoleColor.DarkGray);
            return reduced;
        }

        private void ApplyHeroEnter(Card hero, bool isPlayer, bool megBonus = false)
        {
            var def = hero.Def;
            var hand = isPlayer ? _g.PlayerHand : _g.EnemyHand;
            var deck = isPlayer ? _g.PlayerDeck : _g.EnemyDeck;
            string who = isPlayer ? "" : "Enemy ";

            if (def.EnterDraw > 0) { DrawCards(hand, deck, def.EnterDraw); AddLog($"{who}{def.Name}: drew {def.EnterDraw} card(s).", ConsoleColor.Cyan); }
            if (def.EnterHeal > 0 && isPlayer)
            {
                _g.HealPlayer(def.EnterHeal);
                AddLog($"{def.Name}: healed {def.EnterHeal} HP!", ConsoleColor.Cyan);
                FireHpChanged("Player", _g.PlayerHp, _g.PlayerMaxHp);
            }

            if (def.EnterDirect > 0 || def.AoeExplode)
            {
                int rawDmg = def.AoeExplode ? 10 : def.EnterDirect;
                if (megBonus) rawDmg += 2;
                bool isExp = def.Tags.Contains("Explosion");
                if (ShouldShowMeguminExplosion(isPlayer, def, isExp)) ShowExplosionEffect();

                if (def.AoeExplode && isPlayer)
                {
                    _g.EnemyField.ForEach(e => { e.ReceiveDamage(rawDmg); AddLog($"EXPLOSION!! {e.Def.Name} takes {rawDmg}!", ConsoleColor.Magenta); });
                    _g.EnemyField.RemoveAll(e => e.CurHp <= 0);
                    int bd = ApplyBossDefense(rawDmg, "explosion");
                    _g.DamageEnemy(bd);
                    _g.AddTotalDamage(bd);
                    var spAtk = new Attack("explosion", bd, true);
                    OnSpecialAttack?.Invoke(spAtk, bd);
                    AddLog($"EXPLOSION!! Boss takes {bd} direct!", ConsoleColor.Magenta);
                    FireHpChanged("Enemy", _g.EnemyHp, _g.EnemyMaxHp);
                }
                else if (isPlayer)
                {
                    int bd = ApplyBossDefense(rawDmg, isExp ? "explosion" : "direct");
                    _g.DamageEnemy(bd);
                    _g.AddTotalDamage(bd);
                    var atkEvent = new Attack(isExp ? "explosion" : "direct", bd, isExp);
                    if (isExp) OnSpecialAttack?.Invoke(atkEvent, bd);
                    else OnNormalAttack?.Invoke(atkEvent, bd);
                    AddLog($"{def.Name}: {bd} direct damage!", ConsoleColor.Yellow);
                    FireHpChanged("Enemy", _g.EnemyHp, _g.EnemyMaxHp);
                }
                else
                {
                    _g.DamagePlayer(rawDmg);
                    AddLog($"{who}{def.Name}: {rawDmg} damage to you!", ConsoleColor.Red);
                    FireHpChanged("Player", _g.PlayerHp, _g.PlayerMaxHp);
                }
            }

            if (def.EnterStun && isPlayer && _g.EnemyField.Count > 0)
            {
                var t = _g.EnemyField.OrderBy(e => e.CurHp).First();
                t.Stun();
                AddLog($"{def.Name}: {t.Def.Name} is stunned!", ConsoleColor.Cyan);
            }
            if (def.SelfTap) { hero.Tap(); AddLog($"{def.Name} collapses from exhaustion!", ConsoleColor.DarkGray); }
            if (def.HandAtkBonus && isPlayer)
            {
                int bonus = _g.PlayerHand.Count;
                hero.AddAttack(bonus);
                AddLog($"{def.Name}: +{bonus} ATK from hand size! ({hero.CurAtk} ATK)", ConsoleColor.Cyan);
            }
        }

        private void ApplySpell(Card card, List<Card> hand, List<Card> deck, bool isPlayer, bool megBonus = false)
        {
            var def = card.Def;
            bool isExplo = def.Tags.Contains("Explosion");

            if (def.DirectDmg > 0)
            {
                int rawDmg = def.DirectDmg + (megBonus && isExplo ? 2 : 0);
                if (ShouldShowMeguminExplosion(isPlayer, def, isExplo)) ShowExplosionEffect();
                if (isPlayer)
                {
                    int bd = ApplyBossDefense(rawDmg, isExplo ? "explosion" : "spell");
                    _g.DamageEnemy(bd);
                    _g.AddTotalDamage(bd);
                    LogSpellResolution(def.Name, def.Name, _enemyDef.Name, bd, 0, StatusEffect.None, true);
                    var atkEvent = new Attack(isExplo ? "explosion" : "direct", bd, isExplo);
                    if (isExplo) OnSpecialAttack?.Invoke(atkEvent, bd);
                    else OnNormalAttack?.Invoke(atkEvent, bd);
                    AddLog($"{def.Name}: {bd} direct damage to boss!", ConsoleColor.Yellow);
                    FireHpChanged("Enemy", _g.EnemyHp, _g.EnemyMaxHp);
                }
                else
                {
                    _g.DamagePlayer(rawDmg);
                    LogSpellResolution(def.Name, def.Name, _g.PlayerName, rawDmg, 0, StatusEffect.None, false);
                    AddLog($"Enemy {def.Name}: {rawDmg} to you!", ConsoleColor.Red);
                    FireHpChanged("Player", _g.PlayerHp, _g.PlayerMaxHp);
                }
            }

            if (def.Heal > 0)
            {
                if (isPlayer)
                {
                    _g.HealPlayer(def.Heal);
                    LogSpellResolution(def.Name, def.Name, _g.PlayerName, 0, def.Heal, StatusEffect.None, true);
                    AddLog($"{def.Name}: healed {def.Heal} HP. ({_g.PlayerHp}/{_g.PlayerMaxHp})", ConsoleColor.Cyan);
                    FireHpChanged("Player", _g.PlayerHp, _g.PlayerMaxHp);
                }
                else
                {
                    _g.HealEnemy(def.Heal);
                    LogSpellResolution(def.Name, def.Name, _enemyDef.Name, 0, def.Heal, StatusEffect.None, false);
                    FireHpChanged("Enemy", _g.EnemyHp, _g.EnemyMaxHp);
                }
            }
            if (def.EnemyHeal > 0 && !isPlayer)
            {
                _g.HealEnemy(def.EnemyHeal);
                AddLog($"Enemy heals {def.EnemyHeal} HP!", ConsoleColor.Red);
                FireHpChanged("Enemy", _g.EnemyHp, _g.EnemyMaxHp);
            }
            if (def.Draw > 0) { DrawCards(hand, deck, def.Draw); AddLog($"{def.Name}: drew {def.Draw} card(s).", ConsoleColor.Cyan); }
            if (def.LuckyDraw)
            {
                bool hasKaz = _g.PlayerField.Any(h => h.Def.Char == "kazuma");
                int n = hasKaz ? 2 : 1;
                DrawCards(hand, deck, n);
                AddLog($"Lucky Draw: drew {n}{(hasKaz ? " (Luck!)" : "")} card(s)!", ConsoleColor.Cyan);
            }
            if (def.StealMana > 0 && isPlayer)
            {
                int stolen = Math.Min(def.StealMana, _g.EnemyMana);
                _g.SpendEnemyMana(stolen);
                _g.RestorePlayerMana(stolen);
                AddLog($"Drain Touch: stole {stolen} mana!", ConsoleColor.Cyan);
            }
            if ((def.AtkBuff > 0 || def.DefBuff > 0) && isPlayer) ApplyBuffToAlly(def.AtkBuff, def.DefBuff, def.Permanent);
            if (def.AllAtkBuff > 0)
            {
                var field = isPlayer ? _g.PlayerField : _g.EnemyField;
                field.ForEach(h => h.AddAttack(def.AllAtkBuff));
                AddLog($"{def.Name}: all {(isPlayer ? "allies" : "enemies")} +{def.AllAtkBuff} ATK!", isPlayer ? ConsoleColor.Cyan : ConsoleColor.Red);
            }
            if (def.DestroyType != null && def.DestroyType.Count > 0 && isPlayer)
            {
                var dead = _g.EnemyField.Where(e => e.Def.Tags.Intersect(def.DestroyType).Any()).ToList();
                dead.ForEach(e => AddLog($"{def.Name}: {e.Def.Name} purified!", ConsoleColor.Cyan));
                _g.EnemyField.RemoveAll(e => dead.Contains(e));
                if (!dead.Any()) AddLog($"{def.Name}: no valid targets.", ConsoleColor.DarkGray);
            }
            if (def.FieldAoe > 0 && isPlayer)
            {
                _g.EnemyField.ForEach(e =>
                {
                    bool isHoly = def.HolyAoe > 0 && (e.Def.Tags.Contains("Undead") || e.Def.Tags.Contains("Demon"));
                    int d = isHoly ? def.HolyAoe : def.FieldAoe;
                    e.ReceiveDamage(d);
                    AddLog($"{def.Name}: {e.Def.Name} takes {d}!", ConsoleColor.Yellow);
                });
                _g.EnemyField.RemoveAll(e => e.CurHp <= 0);
            }
            else if (def.FieldAoe > 0 && !isPlayer)
            {
                _g.PlayerField.ForEach(e => e.ReceiveDamage(def.FieldAoe));
                _g.PlayerField.RemoveAll(e => e.CurHp <= 0);
                AddLog($"Enemy {def.Name}: your field takes {def.FieldAoe} each!", ConsoleColor.Red);
            }
            if (def.FieldAoePlayer > 0 && !isPlayer)
            {
                _g.PlayerField.ForEach(e => e.ReceiveDamage(def.FieldAoePlayer));
                _g.PlayerField.RemoveAll(e => e.CurHp <= 0);
                AddLog($"Enemy {def.Name}: poison mist hits field for {def.FieldAoePlayer}!", ConsoleColor.Red);
            }
            if (def.FreezeOne)
            {
                var target = isPlayer ? _g.EnemyField.FirstOrDefault() : _g.PlayerField.FirstOrDefault();
                if (target != null)
                {
                    target.Stun();
                    OnSpecialDamage?.Invoke(StatusEffect.Frozen, 0);
                    LogSpellResolution(def.Name, def.Name, target.Def.Name, 0, 0, StatusEffect.Frozen, isPlayer);
                    AddLog($"{def.Name}: {target.Def.Name} is frozen!", ConsoleColor.Cyan);
                }
            }
            if (def.Bounce && isPlayer && _g.EnemyField.Count > 0)
            {
                var t = _g.EnemyField[0];
                _g.EnemyField.RemoveAt(0);
                _g.EnemyHand.Add(t);
                AddLog($"{def.Name}: {t.Def.Name} returned to enemy hand!", ConsoleColor.Cyan);
            }
        }

        private void ApplyTrap(Card card, bool isPlayer)
        {
            var def = card.Def;
            if (def.BlocksAtk && isPlayer) { _g.EnablePlotArmor(); AddLog("Plot Armor active — next direct hit blocked!", ConsoleColor.Cyan); }
            if (def.Heal > 0 && isPlayer)
            {
                _g.HealPlayer(def.Heal);
                AddLog($"{def.Name}: healed {def.Heal} HP.", ConsoleColor.Cyan);
                FireHpChanged("Player", _g.PlayerHp, _g.PlayerMaxHp);
            }
            if (def.DestroyTapped && isPlayer)
            {
                var dead = _g.EnemyField.Where(h => h.Tapped).ToList();
                dead.ForEach(h => AddLog($"{def.Name}: {h.Def.Name} destroyed!", ConsoleColor.Yellow));
                _g.EnemyField.RemoveAll(h => h.Tapped);
            }
            if (def.DebuffAllAtk > 0 && isPlayer)
            {
                _g.EnemyField.ForEach(h => h.ReduceAttack(def.DebuffAllAtk));
                AddLog($"{def.Name}: all enemies -{def.DebuffAllAtk} ATK!", ConsoleColor.Cyan);
            }
            if (def.ForceTaunt && isPlayer)
            {
                var darkness = _g.PlayerField.FirstOrDefault(h => h.Def.Char == "darkness");
                if (darkness != null) { darkness.ActivateForceTaunt(); AddLog("Darkness Taunts: enemies must attack Darkness!", ConsoleColor.Cyan); }
                else { _g.HealPlayer(4); AddLog("Darkness absent — healed 4 HP instead.", ConsoleColor.Cyan); }
            }
            if (!isPlayer && def.Heal > 0)
            {
                _g.HealEnemy(def.Heal);
                FireHpChanged("Enemy", _g.EnemyHp, _g.EnemyMaxHp);
            }
        }

        private void ApplyBuffToAlly(int atkB, int defB, bool permanent)
        {
            if (!_g.PlayerField.Any()) { AddLog("No allies to buff.", ConsoleColor.DarkGray); return; }
            var target = _g.PlayerField.OrderByDescending(h => h.CurAtk).First();
            target.AddAttack(atkB);
            target.AddDefense(defB);
            AddLog($"{target.Def.Name}: +{atkB} ATK, +{defB} DEF{(permanent ? " (perm)" : "")}!", ConsoleColor.Cyan);
        }

        private static void DrawCards(List<Card> hand, List<Card> deck, int n)
        {
            for (int i = 0; i < n && deck.Count > 0; i++)
            {
                hand.Add(deck[0]);
                deck.RemoveAt(0);
            }
        }

        private void CleanFields()
        {
            _g.PlayerField.RemoveAll(h => h.IsDefeated());
            _g.EnemyField.RemoveAll(h => h.IsDefeated());
        }

        private bool ShouldShowMeguminExplosion(bool isPlayer, CardDef def, bool isExplosionCard)
        {
            return isPlayer
                && isExplosionCard
                && _charDef.Key == "megumin"
                && def.Char == "megumin";
        }

        private static void ShowExplosionEffect()
        {
            Console.Clear();
            Console.ForegroundColor = ConsoleColor.Red;
            string[] lines = {
              "███████╗██╗  ██╗██████╗ ██╗      ██████╗ ███████╗██╗ ██████╗ ███╗   ██╗██╗",
              "██╔════╝╚██╗██╔╝██╔══██╗██║     ██╔═══██╗██╔════╝██║██╔═══██╗████╗  ██║██║",
              "█████╗   ╚███╔╝ ██████╔╝██║     ██║   ██║███████╗██║██║   ██║██╔██╗ ██║██║",
              "██╔══╝   ██╔██╗ ██╔═══╝ ██║     ██║   ██║╚════██║██║██║   ██║██║╚██╗██║╚═╝",
              "███████╗██╔╝ ██╗██║     ███████╗╚██████╔╝███████║██║╚██████╔╝██║ ╚████║██╗",
              "╚══════╝╚═╝  ╚═╝╚═╝     ╚══════╝ ╚═════╝ ╚══════╝╚═╝ ╚═════╝ ╚═╝  ╚═══╝╚═╝",
              "",
              "        💥💥💥💥💥💥💥💥💥💥💥💥💥💥💥",
            };
            foreach (var l in lines) Console.WriteLine(l);
            Console.ResetColor();
            System.Threading.Thread.Sleep(600);
        }

        private void AddLog(string msg, ConsoleColor color = ConsoleColor.Gray)
        {
            _g.AddLog(msg, color);
        }
    }

    // ══════════════════════════════════════════════════════════════
    //  GAME ENGINE  — orchestrates everything (menus, flow, render)
    // ══════════════════════════════════════════════════════════════
    class GameEngine
    {
        private static readonly Random _rng = new Random();

        private List<CardDef> _allCards;
        private List<CharDef> _chars;
        private List<EnemyDef> _enemies;
        private GameState _g;
        private CharDef _selectedChar;
        private EnemyDef _selectedEnemy;
        private Binder _binder;
        private FileManager _fileManager;
        private PullMechanics _pullMechanics;
        private TypeAdvantageService _typeService;
        private BattleEngine _battleEngine;
        private bool _skipBattle;

        public GameEngine()
        {
            _fileManager = new FileManager();
            var builtIn = CardDatabase.Build();
            _allCards = _fileManager.LoadCardDatabase(builtIn);
            AssignCardNumbers(_allCards);
            _chars = CharDatabase.Build();
            _enemies = EnemyDatabase.Build();
            _binder = new Binder(_allCards, _fileManager);
            _pullMechanics = new PullMechanics(_allCards);
            _typeService = new TypeAdvantageService();
        }

        // Assign CardNumber enum values by matching string IDs
        private void AssignCardNumbers(List<CardDef> cards)
        {
            foreach (var c in cards)
            {
                if (Enum.TryParse<CardNumber>(c.Id.ToUpper().Replace("-", "_"), ignoreCase: true, out var cn))
                    c.CardNum = cn;
            }
        }

        // ══════════════════════════════════════
        //  MAIN LOOP
        // ══════════════════════════════════════
        public void Run()
        {
            while (true)
            {
                ShowTitleScreen();
                int menuChoice = ShowMainMenu();
                if (menuChoice == 5) break;   // Exit

                if (menuChoice == 2)
                {
                    DoPullSession();
                    continue;
                }
                if (menuChoice == 3)
                {
                    _binder.Display();
                    UI.Write("\n  Press ENTER to return to menu...", ConsoleColor.DarkGray);
                    Console.ReadLine();
                    continue;
                }
                if (menuChoice == 4)
                {
                    DoDeleteSave();
                    continue;
                }

                // menuChoice == 1 → Play
                if (_binder.TotalPulled == 0)
                {
                    Console.Clear();
                    UI.WriteLine("\n  You have no pulled cards yet! Do a pull first.", ConsoleColor.Red);
                    UI.Write("  Press ENTER...", ConsoleColor.DarkGray);
                    Console.ReadLine();
                    continue;
                }

                string name = PromptName();

                // Player selects ONE pulled card for their battle deck bonus.
                CardDef pickedCard = ShowCardSelect();
                _selectedChar = AutoSelectCharacter(pickedCard);
                _selectedEnemy = ShowEnemySelect();

                StartGame(name, pickedCard);
                PlayGame();
                ShowResult();

                UI.Write("\n  Play again? [Y/N]: ", ConsoleColor.DarkGray);
                if (Console.ReadLine()?.Trim().ToUpper() != "Y") break;
            }
            UI.PrintCentered("Thanks for playing KonoSuba TCG!", ConsoleColor.DarkMagenta);
        }

        // ══════════════════════════════════════
        //  MAIN MENU
        // ══════════════════════════════════════
        int ShowMainMenu()
        {
            while (true)
            {
                Console.Clear();
                UI.DrawBox(60, ConsoleColor.DarkMagenta);
                UI.PrintCentered("⚔  KonoSuba TCG  ⚔", ConsoleColor.Yellow);
                UI.PrintCentered("God's Blessing on This Wonderful World", ConsoleColor.DarkGray);
                Console.WriteLine();
                UI.PrintCentered($"Binder: {_binder.TotalPulled}/{_allCards.Count} cards collected", ConsoleColor.DarkCyan);
                Console.WriteLine();
                UI.WriteLine("  [1] ⚔  Play Battle", ConsoleColor.White);
                UI.WriteLine("  [2] 🎴  Pull Cards (Gacha)", ConsoleColor.Cyan);
                UI.WriteLine("  [3] 📖  View Binder", ConsoleColor.DarkYellow);
                UI.WriteLine("  [4] 🗑  Delete Save", ConsoleColor.Red);
                UI.WriteLine("  [5] 🚪  Exit", ConsoleColor.DarkGray);
                Console.WriteLine();
                UI.Write("  Choice: ", ConsoleColor.DarkGray);
                string input = Console.ReadLine()?.Trim();
                if (int.TryParse(input, out int c) && c >= 1 && c <= 5) return c;
                UI.WriteLine("  ✘ Invalid choice. Enter 1–5.", ConsoleColor.Red);
            }
        }

        void DoDeleteSave()
        {
            Console.Clear();
            UI.DrawBox(60, ConsoleColor.DarkRed);
            UI.PrintCentered("DELETE SAVE", ConsoleColor.Yellow);
            UI.PrintCentered("This will erase your saved binder progress.", ConsoleColor.DarkGray);
            Console.WriteLine();

            if (_binder.TotalPulled == 0 && !_fileManager.HasBinderSave())
            {
                UI.WriteLine("  There is no save data to delete.", ConsoleColor.DarkYellow);
                UI.Write("  Press ENTER to return to menu...", ConsoleColor.DarkGray);
                Console.ReadLine();
                return;
            }

            UI.Write("  Are you sure? [Y/N]: ", ConsoleColor.DarkGray);
            string confirm = Console.ReadLine()?.Trim().ToUpperInvariant();

            if (confirm != "Y")
            {
                UI.WriteLine("  Delete cancelled. Your binder is safe.", ConsoleColor.Cyan);
                UI.Write("  Press ENTER to return to menu...", ConsoleColor.DarkGray);
                Console.ReadLine();
                return;
            }

            bool deleted = _binder.ResetProgress();
            UI.WriteLine(
                deleted
                    ? "  Save deleted. Binder progress has been reset."
                    : "  There is no save data to delete.",
                deleted ? ConsoleColor.DarkGreen : ConsoleColor.DarkYellow);
            UI.Write("  Press ENTER to return to menu...", ConsoleColor.DarkGray);
            Console.ReadLine();
        }

        // ══════════════════════════════════════
        //  PULL SESSION
        // ══════════════════════════════════════
        void DoPullSession()
        {
            Console.Clear();
            UI.DrawBox(60, ConsoleColor.DarkMagenta);
            UI.PrintCentered("🎴  CARD PULL  🎴", ConsoleColor.Yellow);
            UI.PrintCentered("5 cards will be drawn at random!", ConsoleColor.DarkGray);
            Console.WriteLine();
            UI.Write("  Press ENTER to pull 5 cards...", ConsoleColor.DarkCyan);
            Console.ReadLine();

            // Pull exactly 5
            List<CardDef> pulled = _pullMechanics.Pull();

            Console.Clear();
            UI.DrawBox(60, ConsoleColor.DarkMagenta);
            UI.PrintCentered("✨  YOU GOT  ✨", ConsoleColor.Yellow);
            Console.WriteLine();

            for (int i = 0; i < pulled.Count; i++)
                CardPrinter.PrintCard(pulled[i], i + 1);

            // Save to binder
            _binder.AddPulled(pulled.Select(c => c.Id));

            Console.WriteLine();
            UI.PrintCentered($"Binder updated: {_binder.TotalPulled}/{_allCards.Count} collected", ConsoleColor.DarkGreen);

            // Show binder immediately after pull
            Console.WriteLine();
            UI.Write("  Press ENTER to see your binder...", ConsoleColor.DarkGray);
            Console.ReadLine();
            _binder.Display();
            UI.Write("\n  Press ENTER to return to menu...", ConsoleColor.DarkGray);
            Console.ReadLine();
        }

        // ══════════════════════════════════════
        //  PRE-BATTLE CARD SELECT FROM BINDER
        // ══════════════════════════════════════
        CardDef ShowCardSelect()
        {
            var pulledCards = _binder.GetPulledCards();
            Console.Clear();
            UI.DrawBox(60, ConsoleColor.DarkMagenta);
            UI.PrintCentered("SELECT YOUR BATTLE CARD", ConsoleColor.Yellow);
            UI.PrintCentered("Choose one card from your binder to lead into battle", ConsoleColor.DarkGray);
            Console.WriteLine();

            // Use polymorphic UserPlayer.SelectCard()
            var user = new UserPlayer("Selector");
            return user.SelectCard(pulledCards);
        }

        CharDef AutoSelectCharacter(CardDef pickedCard)
        {
            if (pickedCard != null && !string.IsNullOrWhiteSpace(pickedCard.Char))
            {
                var matched = _chars.FirstOrDefault(c =>
                    c.Key.Equals(pickedCard.Char, StringComparison.OrdinalIgnoreCase));

                if (matched != null)
                    return matched;
            }

            return _chars.First();
        }

        EnemyDef AutoSelectEnemy(Func<EnemyDef, bool> predicate = null)
        {
            var pool = predicate == null ? _enemies : _enemies.Where(predicate).ToList();
            if (pool.Count == 0) pool = _enemies;
            return pool[_rng.Next(pool.Count)];
        }

        // ══════════════════════════════════════
        //  ENEMY SELECT
        // ══════════════════════════════════════
        EnemyDef ShowEnemySelect()
        {
            while (true)
            {
                Console.Clear();
                UI.DrawBox(72, ConsoleColor.DarkRed);
                UI.PrintCentered("CHOOSE YOUR OPPONENT", ConsoleColor.Yellow);
                UI.PrintCentered("Pick a specific foe or let the game roll one for you", ConsoleColor.DarkGray);
                Console.WriteLine();
                for (int i = 0; i < _enemies.Count; i++)
                {
                    var enemy = _enemies[i];
                    UI.Write($"  [{i + 1}] ", ConsoleColor.DarkGray);
                    UI.Write($"{enemy.Emoji} {enemy.Name,-24}", enemy.Color);
                    UI.Write($"  HP:{enemy.Hp,-4}", ConsoleColor.Red);
                    UI.WriteLine($"  {enemy.Difficulty}", DiffColor(enemy.Difficulty));
                }
                Console.WriteLine();
                UI.WriteLine("  [R1] Random Enemy", ConsoleColor.White);
                UI.WriteLine("  [R2] Random Monster", ConsoleColor.Cyan);
                UI.WriteLine("  [R3] Random Boss", ConsoleColor.Red);
                Console.WriteLine();
                UI.Write("  Choice: ", ConsoleColor.DarkGray);
                string input = Console.ReadLine()?.Trim();

                EnemyDef selected = null;
                if (int.TryParse(input, out int enemyIndex) && enemyIndex >= 1 && enemyIndex <= _enemies.Count)
                {
                    selected = _enemies[enemyIndex - 1];
                }
                else
                {
                    string roll = input?.ToUpperInvariant();
                    if (roll == "R1") selected = AutoSelectEnemy(IsRegularEnemy);
                    else if (roll == "R2") selected = AutoSelectEnemy(IsMonsterEnemy);
                    else if (roll == "R3") selected = AutoSelectEnemy(IsBossEnemy);
                }

                if (selected == null)
                {
                    UI.WriteLine("  ✘ Invalid choice. Pick an enemy number or use R1, R2, or R3.", ConsoleColor.Red);
                    continue;
                }

                Console.WriteLine();
                UI.Write("  Rolled Opponent: ", ConsoleColor.DarkGray);
                UI.Write($"{selected.Emoji} {selected.Name}", selected.Color);
                UI.WriteLine($"  [{selected.Difficulty}]", DiffColor(selected.Difficulty));
                UI.WriteLine($"  {selected.Class}", ConsoleColor.DarkGray);
                UI.Write("  Signature Spell: ", ConsoleColor.Magenta);
                UI.WriteLine(selected.SignatureSpell, ConsoleColor.White);
                UI.Write("  Fight this target? [Y/N]: ", ConsoleColor.DarkGray);
                if (Console.ReadLine()?.Trim().ToUpper() == "Y")
                    return selected;
            }
        }

        bool IsBossEnemy(EnemyDef enemy)
        {
            return enemy.Difficulty.Contains("Boss") || enemy.Difficulty.Contains("Nightmare");
        }

        bool IsMonsterEnemy(EnemyDef enemy)
        {
            string text = $"{enemy.Name} {enemy.Class}".ToLowerInvariant();
            return text.Contains("slime")
                || text.Contains("chimera")
                || text.Contains("fortress")
                || text.Contains("devil")
                || text.Contains("demon");
        }

        bool IsRegularEnemy(EnemyDef enemy)
        {
            return !IsBossEnemy(enemy) && !IsMonsterEnemy(enemy);
        }

        // ══════════════════════════════════════
        //  SCREENS
        // ══════════════════════════════════════
        void ShowTitleScreen()
        {
            Console.Clear();
            UI.DrawBox(60, ConsoleColor.DarkMagenta);
            UI.PrintCentered("⚔  KonoSuba TCG  ⚔", ConsoleColor.Yellow);
            UI.PrintCentered("God's Blessing on This Wonderful World", ConsoleColor.DarkGray);
            UI.PrintCentered("────────────────────────────────────", ConsoleColor.DarkGray);
            UI.PrintCentered("TRADING CARD GAME", ConsoleColor.Magenta);
            Console.WriteLine();
            UI.PrintCentered("RULES", ConsoleColor.DarkYellow);
            UI.PrintCentered("• Pull cards from the gacha to fill your binder", ConsoleColor.Gray);
            UI.PrintCentered("• Pick one binder card and its hero joins the battle", ConsoleColor.Gray);
            UI.PrintCentered("• Choose a random enemy, monster, or boss to fight", ConsoleColor.Gray);
            UI.PrintCentered("• Reduce the enemy boss HP to 0 to win", ConsoleColor.Gray);
            UI.PrintCentered("• Type advantage: Holy > Undead/Demon", ConsoleColor.Gray);
            UI.PrintCentered("• Gain +1 Mana each turn (max 10)", ConsoleColor.Gray);
            UI.PrintCentered("• Turn: Draw → Main → Battle → Enemy", ConsoleColor.Gray);
            Console.WriteLine();
            UI.PrintCentered("Press ENTER to begin...", ConsoleColor.DarkCyan);
            Console.ReadLine();
        }

        string PromptName()
        {
            Console.Clear();
            UI.DrawBox(60, ConsoleColor.DarkMagenta);
            UI.PrintCentered("ENTER YOUR NAME, ADVENTURER", ConsoleColor.Yellow);
            Console.WriteLine();
            UI.Write("  Name: ", ConsoleColor.DarkGray);
            string name = Console.ReadLine()?.Trim();
            return string.IsNullOrEmpty(name) ? "Adventurer" : name;
        }

        // ══════════════════════════════════════
        //  GAME SETUP
        // ══════════════════════════════════════
        void StartGame(string name, CardDef pickedCard)
        {
            _g = new GameState(
                name,
                _selectedChar.Hp,
                _selectedEnemy.Hp,
                BuildDeck(_selectedChar.DeckIds),
                BuildDeck(_selectedEnemy.DeckIds)
            );

            // Inject the player's picked card at front of deck
            if (pickedCard != null)
            {
                var pickedInstance = RuntimeCardFactory.Create(pickedCard);
                _g.PlayerDeck.Insert(0, pickedInstance);
                AddLog($"Your battle card {pickedCard.Name} is ready!", ConsoleColor.Cyan);
            }

            // Wire up battle engine with events
            _battleEngine = new BattleEngine(_g, _selectedChar, _selectedEnemy, _typeService);

            // Subscribe to events — display updates
            _battleEngine.OnNormalAttack += (atk, dmg) =>
                AddLog($"[{atk.Name}] dealt {dmg} damage.", ConsoleColor.Yellow);
            _battleEngine.OnSpecialAttack += (atk, dmg) =>
                AddLog($"[SPECIAL: {atk.Name}] dealt {dmg} damage!", ConsoleColor.Magenta);
            _battleEngine.OnTypeAdvantage += (reason, mult) =>
                AddLog($"⚡ Type advantage! {reason} (x{mult:0.##})", ConsoleColor.DarkYellow);
            _battleEngine.OnSpecialDamage += (status, dmg) =>
            {
                if (dmg > 0) AddLog($"[{status}] status deals {dmg} damage!", ConsoleColor.DarkRed);
            };
            _battleEngine.OnHpChanged += (who, cur, max) =>
                AddLog($"  → {who} HP: {cur}/{max}", ConsoleColor.DarkGray);
            _battleEngine.OnBattleEnd += (won) =>
                AddLog(won ? "🏆 VICTORY!" : "💀 Defeated...", won ? ConsoleColor.Yellow : ConsoleColor.Red);

            // AI also picks a card via polymorphism
            var aiPlayer = new AIPlayer(_selectedEnemy.Name);
            var aiCardDef = aiPlayer.SelectCard(_allCards.Where(c => _selectedEnemy.DeckIds.Contains(c.Id)).ToList());
            if (aiCardDef != null)
                AddLog($"Enemy Vanguard: {aiCardDef.Name}", ConsoleColor.Red);

            int startHand = _selectedChar.Passive == "advancedMagic" ? 6 : 4;
            DrawCards(_g.PlayerHand, _g.PlayerDeck, startHand);
            DrawCards(_g.EnemyHand, _g.EnemyDeck, 4);

            if (_selectedChar.Passive == "explosionObsessed")
            {
                var m1 = RuntimeCardFactory.Create(_allCards.First(c => c.Id == "m1"));
                _g.PlayerHand.Insert(0, m1);
                AddLog("Megumin is in your hand, ready to EXPLODE!", ConsoleColor.Magenta);
            }
            if (_selectedChar.Passive == "ironBody")
            {
                var dk = RuntimeCardFactory.Create(_allCards.First(c => c.Id == "d1"));
                dk.Tap();
                _g.PlayerField.Add(dk);
            }
            if (_selectedChar.Passive == "divineGrace")
                _g.ResetBattleFlags();

            string intro = _selectedChar.Intro.Replace("%s", _g.PlayerName);
            AddLog(intro, ConsoleColor.Cyan);
            AddLog($"{_selectedChar.Name}'s signature spell: {_selectedChar.SignatureSpell}", ConsoleColor.Magenta);
            AddLog($"Facing: {_selectedEnemy.Emoji} {_selectedEnemy.Name}", ConsoleColor.Yellow);
            AddLog($"{_selectedEnemy.Name}'s signature spell: {_selectedEnemy.SignatureSpell}", ConsoleColor.Red);
        }

        // ══════════════════════════════════════
        //  MAIN GAME LOOP
        // ══════════════════════════════════════
        void PlayGame()
        {
            while (!_g.GameOver)
            {
                _battleEngine.StartDrawPhase();
                if (_g.GameOver) break;
                MainPhase();
                if (_g.GameOver) break;
                BattlePhase();
                if (_g.GameOver) break;
                _battleEngine.RunEnemyTurn();
                if (_g.GameOver) break;
                _g.AdvanceTurn();
            }
        }

        void MainPhase()
        {
            _g.SetPhase(GamePhase.Main);
            while (true)
            {
                RenderBoard();
                Console.WriteLine();
                UI.Write("  [1-9] Play card   [B] Battle Phase   [E] End Turn   [L] View Log  > ", ConsoleColor.DarkGray);
                string input = Console.ReadLine()?.Trim().ToUpper();

                if (input == "B") return;
                if (input == "E") { _skipBattle = true; return; }
                if (input == "L") { ShowFullLog(); continue; }

                if (int.TryParse(input, out int cardNum) && cardNum >= 1 && cardNum <= _g.PlayerHand.Count)
                {
                    _battleEngine.PlayCardFromHand(cardNum - 1);
                    _battleEngine.CheckWin();
                    if (_g.GameOver) return;
                }
                else
                {
                    AddLog("✘ Invalid input. Use card number, B, E, or L.", ConsoleColor.DarkGray);
                }
            }
        }

        void BattlePhase()
        {
            if (_skipBattle) { _skipBattle = false; return; }
            _g.SetPhase(GamePhase.Battle);

            while (true)
            {
                RenderBoard();
                var ready = _g.PlayerField.Where(h => !h.Tapped).ToList();
                if (!ready.Any()) { AddLog("No heroes ready to attack.", ConsoleColor.DarkGray); return; }

                Console.WriteLine();
                UI.WriteLine("  Battle Phase — select attacker:", ConsoleColor.Red);
                for (int i = 0; i < ready.Count; i++)
                {
                    var h = ready[i];
                    UI.Write($"    [{i + 1}] ", ConsoleColor.DarkGray);
                    UI.Write($"{h.Def.Name}", ConsoleColor.White);
                    UI.WriteLine($"  ATK:{h.CurAtk} DEF:{h.CurDef} HP:{h.CurHp}", ConsoleColor.DarkCyan);
                }
                Console.WriteLine();
                UI.Write("  [E] End Battle Phase  > ", ConsoleColor.DarkGray);
                string input = Console.ReadLine()?.Trim().ToUpper();
                if (input == "E") return;

                if (int.TryParse(input, out int aIdx) && aIdx >= 1 && aIdx <= ready.Count)
                {
                    SelectTarget(ready[aIdx - 1]);
                    _battleEngine.CheckWin();
                    if (_g.GameOver) return;
                }
                else
                {
                    UI.WriteLine("  ✘ Invalid attacker choice.", ConsoleColor.Red);
                }
            }
        }

        void SelectTarget(Card attacker)
        {
            Console.WriteLine();
            UI.WriteLine("  Select target:", ConsoleColor.DarkYellow);
            UI.WriteLine("    [0] Attack enemy boss directly", ConsoleColor.Red);
            for (int i = 0; i < _g.EnemyField.Count; i++)
            {
                var e = _g.EnemyField[i];
                UI.Write($"    [{i + 1}] ", ConsoleColor.DarkGray);
                UI.Write($"{e.Def.Name}", ConsoleColor.Red);
                UI.Write($"  ATK:{e.CurAtk} DEF:{e.CurDef} HP:{e.CurHp}", ConsoleColor.DarkGray);
                if (e.Def.Tags.Contains("Taunt")) UI.Write(" [TAUNT]", ConsoleColor.Yellow);
                Console.WriteLine();
            }
            UI.Write("  > ", ConsoleColor.DarkGray);
            string t = Console.ReadLine()?.Trim();

            if (!int.TryParse(t, out int tidx))
            {
                UI.WriteLine("  ✘ Invalid target.", ConsoleColor.Red);
                return;
            }

            bool hasTaunt = _g.EnemyField.Any(h => h.Def.Tags.Contains("Taunt"));
            if (tidx == 0)
            {
                if (hasTaunt) { AddLog("A Taunt creature is blocking — attack them first!", ConsoleColor.Red); return; }
                _battleEngine.DoDirectAttack(attacker);
            }
            else if (tidx >= 1 && tidx <= _g.EnemyField.Count)
            {
                _battleEngine.DoCreatureAttack(attacker, _g.EnemyField[tidx - 1]);
            }
            else
            {
                UI.WriteLine("  ✘ Invalid target number.", ConsoleColor.Red);
            }
        }

        // ══════════════════════════════════════
        //  BOARD RENDER
        // ══════════════════════════════════════
        void RenderBoard()
        {
            Console.Clear();
            // Enemy panel
            UI.DrawLine(70, ConsoleColor.DarkRed);
            UI.Write($"  {_selectedEnemy.Emoji} {_selectedEnemy.Name,-22}", _selectedEnemy.Color);
            UI.Write("  HP: ");
            UI.Write($"{_g.EnemyHp}/{_g.EnemyMaxHp}", HpColor(_g.EnemyHp, _g.EnemyMaxHp));
            UI.Write("  Mana: ");
            UI.Write(new string('◆', _g.EnemyMana), ConsoleColor.Magenta);
            UI.Write(new string('◇', _g.EnemyMaxMana - _g.EnemyMana), ConsoleColor.DarkGray);
            UI.Write($"  Hand:{_g.EnemyHand.Count}  Deck:{_g.EnemyDeck.Count}", ConsoleColor.DarkGray);
            Console.WriteLine();
            DrawHpBar(_g.EnemyHp, _g.EnemyMaxHp, ConsoleColor.Red, 50);

            Console.WriteLine();
            UI.WriteLine("  ⚔  Enemy Generals:", ConsoleColor.DarkGray);
            if (!_g.EnemyField.Any()) UI.WriteLine("     (none)", ConsoleColor.DarkGray);
            else foreach (var c in _g.EnemyField) PrintFieldCard(c, false);

            UI.DrawLine(70, ConsoleColor.DarkMagenta);

            UI.WriteLine("  🛡  Your Party:", ConsoleColor.DarkGray);
            if (!_g.PlayerField.Any()) UI.WriteLine("     (none)", ConsoleColor.DarkGray);
            else foreach (var c in _g.PlayerField) PrintFieldCard(c, true);
            Console.WriteLine();

            UI.DrawLine(70, ConsoleColor.DarkCyan);
            UI.Write($"  {_selectedChar.Emoji} {_g.PlayerName,-20}", _selectedChar.Color);
            UI.Write("  HP: ");
            UI.Write($"{_g.PlayerHp}/{_g.PlayerMaxHp}", HpColor(_g.PlayerHp, _g.PlayerMaxHp));
            UI.Write("  Mana: ");
            UI.Write(new string('◆', _g.PlayerMana), ConsoleColor.Blue);
            UI.Write(new string('◇', _g.PlayerMaxMana - _g.PlayerMana), ConsoleColor.DarkGray);
            if (_g.PlotArmor) UI.Write("  🛡 Plot Armor", ConsoleColor.Cyan);
            Console.WriteLine();
            DrawHpBar(_g.PlayerHp, _g.PlayerMaxHp, ConsoleColor.Cyan, 50);

            Console.WriteLine();
            UI.WriteLine($"  🃏 Your Hand ({_g.PlayerHand.Count} cards, Mana: {_g.PlayerMana}/{_g.PlayerMaxMana}):", ConsoleColor.DarkGray);
            for (int i = 0; i < _g.PlayerHand.Count; i++) PrintHandCard(i, _g.PlayerHand[i]);

            Console.WriteLine();
            UI.DrawLine(70, ConsoleColor.DarkGray);
            UI.WriteLine("  Recent Events:", ConsoleColor.DarkGray);
            foreach (var (msg, col) in _g.Log.Take(6))
                UI.WriteLine($"    {msg}", col);
            UI.DrawLine(70, ConsoleColor.DarkGray);

            UI.Write($"  Turn {_g.Turn}  ", ConsoleColor.DarkGray);
            string phaseStr = _g.Phase switch
            {
                GamePhase.Main => "MAIN PHASE",
                GamePhase.Battle => "BATTLE PHASE",
                GamePhase.Enemy => "ENEMY TURN",
                _ => "DRAW PHASE"
            };
            UI.WriteLine(phaseStr, PhaseColor(_g.Phase));
        }

        void PrintFieldCard(Card c, bool isPlayer)
        {
            string status = c.Tapped ? "[TAP]    " : "         ";
            string stun = c.Stunned ? "[FROZEN] " : "";
            UI.Write($"     {status}", ConsoleColor.DarkGray);
            UI.Write($"{c.Def.Name,-22}", isPlayer ? ConsoleColor.White : ConsoleColor.Red);
            UI.Write($"  A:{c.CurAtk,-3}", ConsoleColor.Red);
            UI.Write($" D:{c.CurDef,-3}", ConsoleColor.Blue);
            UI.Write($" HP:{c.CurHp,-3}", ConsoleColor.Cyan);
            if (c.Def.Tags.Any()) UI.Write($"  [{string.Join(",", c.Def.Tags)}]", ConsoleColor.DarkYellow);
            if (stun.Length > 0) UI.Write(stun, ConsoleColor.Cyan);
            Console.WriteLine();
        }

        void PrintHandCard(int idx, Card c)
        {
            int finalCost = Math.Max(0, c.Def.Cost + CharSpellCostModForRender(c));
            bool affordable = _g.PlayerMana >= finalCost;

            UI.Write($"    [{idx + 1}] ", ConsoleColor.DarkGray);
            UI.Write($"{c.Def.Name,-26}", affordable ? ConsoleColor.White : ConsoleColor.DarkGray);
            UI.Write($"  Cost:{finalCost}", affordable ? ConsoleColor.Magenta : ConsoleColor.DarkGray);
            UI.Write($"  [{CardPrinter.RarityStr(c.Def.Rarity)}]", CardPrinter.RarityColor(c.Def.Rarity));
            UI.Write($"  {c.Def.Type}", CardPrinter.TypeColor(c.Def.Type));
            if (c.Def.Type == CardType.Hero)
                UI.Write($"  A:{c.Def.Atk} D:{c.Def.Def} HP:{c.Def.Hp}", ConsoleColor.DarkCyan);
            Console.WriteLine();
            UI.WriteLine($"         {c.Def.Effect}", ConsoleColor.DarkGray);
        }

        int CharSpellCostModForRender(Card card)
        {
            if (_selectedChar == null) return 0;
            if (_selectedChar.Passive == "sacredAura" && card.Def.Tags.Contains("Holy")) return -1;
            if (_selectedChar.Passive == "divineGrace" && card.Def.Type == CardType.Spell && _g.Turn % 2 == 1) return -1;
            return 0;
        }

        void DrawHpBar(int hp, int max, ConsoleColor color, int width)
        {
            int filled = max > 0 ? (int)((double)hp / max * width) : 0;
            UI.Write("  [", ConsoleColor.DarkGray);
            UI.Write(new string('█', filled), color);
            UI.Write(new string('░', width - filled), ConsoleColor.DarkGray);
            UI.WriteLine("]", ConsoleColor.DarkGray);
        }

        void ShowFullLog()
        {
            Console.Clear();
            UI.PrintCentered("== BATTLE LOG ==", ConsoleColor.Yellow);
            foreach (var (msg, col) in _g.Log)
                UI.WriteLine($"  {msg}", col);
            UI.Write("\n  Press ENTER to continue...", ConsoleColor.DarkGray);
            Console.ReadLine();
        }

        void ShowResult()
        {
            Console.Clear();
            bool won = _g.PlayerWon;
            UI.DrawBox(60, won ? ConsoleColor.Yellow : ConsoleColor.DarkRed);
            if (won)
            {
                UI.PrintCentered("✦  VICTORY!  ✦", ConsoleColor.Yellow);
                UI.PrintCentered($"{_selectedEnemy.Emoji} {_selectedEnemy.Name} has fallen!", ConsoleColor.White);
                UI.PrintCentered($"{_g.PlayerName} saved this wonderful world!", ConsoleColor.Cyan);
            }
            else
            {
                UI.PrintCentered("💀  DEFEATED  💀", ConsoleColor.Red);
                UI.PrintCentered($"{_g.PlayerName} was defeated by {_selectedEnemy.Emoji} {_selectedEnemy.Name}!", ConsoleColor.White);
                UI.PrintCentered("\"This useless party...\"", ConsoleColor.DarkGray);
            }
            Console.WriteLine();
            UI.PrintCentered("─── SCORE ───", ConsoleColor.DarkGray);
            PrintScore("TURNS SURVIVED", $"{_g.Turn}");
            PrintScore("TOTAL DMG DEALT", $"{_g.TotalDmgDealt}");
            PrintScore("REMAINING HP", $"{_g.PlayerHp}/{_g.PlayerMaxHp}");
            PrintScore("PARTY ON FIELD", $"{_g.PlayerField.Count}");
            PrintScore("ENEMY HP LEFT", $"{_g.EnemyHp}/{_g.EnemyMaxHp}");
            UI.DrawLine(60, won ? ConsoleColor.Yellow : ConsoleColor.DarkRed);
        }

        void PrintScore(string label, string value)
        {
            UI.Write($"  {label,-22}", ConsoleColor.DarkGray);
            UI.WriteLine(value, ConsoleColor.Yellow);
        }

        // ── Deck builder ──
        List<Card> BuildDeck(string[] ids)
        {
            var deck = ids.Select(id =>
            {
                var def = _allCards.FirstOrDefault(c => c.Id == id);
                return def != null ? RuntimeCardFactory.Create(def) : null;
            }).Where(c => c != null).ToList();
            Shuffle(deck);
            return deck;
        }

        static void Shuffle<T>(List<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = _rng.Next(i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }

        static void DrawCards(List<Card> hand, List<Card> deck, int n)
        {
            for (int i = 0; i < n && deck.Count > 0; i++)
            {
                hand.Add(deck[0]);
                deck.RemoveAt(0);
            }
        }

        void AddLog(string msg, ConsoleColor color = ConsoleColor.Gray)
        {
            if (_g == null) return;
            _g.AddLog(msg, color);
        }

        // ── Color helpers ──
        ConsoleColor HpColor(int hp, int max) =>
            (double)hp / max > 0.55 ? ConsoleColor.Cyan :
            (double)hp / max > 0.28 ? ConsoleColor.Yellow : ConsoleColor.Red;

        ConsoleColor PhaseColor(GamePhase p) => p switch
        {
            GamePhase.Main => ConsoleColor.Magenta,
            GamePhase.Battle => ConsoleColor.Red,
            GamePhase.Enemy => ConsoleColor.Yellow,
            _ => ConsoleColor.Cyan,
        };

        ConsoleColor DiffColor(string diff) =>
            diff.Contains("Hard") || diff.Contains("Nightmare") ? ConsoleColor.Red :
            diff.Contains("Normal") || diff.Contains("Boss") ? ConsoleColor.Yellow :
            ConsoleColor.Green;
    }

    // ══════════════════════════════════════════════════════════════
    //  UI HELPERS  (static utility — no game logic)
    // ══════════════════════════════════════════════════════════════
    static class UI
    {
        public static void Write(string s, ConsoleColor c = ConsoleColor.Gray)
        { Console.ForegroundColor = c; Console.Write(s); Console.ResetColor(); }

        public static void WriteLine(string s, ConsoleColor c = ConsoleColor.Gray)
        { Console.ForegroundColor = c; Console.WriteLine(s); Console.ResetColor(); }

        public static void PrintCentered(string s, ConsoleColor c = ConsoleColor.Gray)
        {
            int pad = Math.Max(0, (Console.WindowWidth - s.Length) / 2);
            Write(new string(' ', pad));
            WriteLine(s, c);
        }

        public static void DrawLine(int w, ConsoleColor c) =>
            WriteLine(new string('─', w), c);

        public static void DrawBox(int w, ConsoleColor c)
        {
            WriteLine("  ╔" + new string('═', w - 4) + "╗", c);
            WriteLine("  ╚" + new string('═', w - 4) + "╝", c);
        }
    }

    // ══════════════════════════════════════════════════════════════
    //  CARD DATABASE  (built-in fallback — used when cards.txt absent)
    // ══════════════════════════════════════════════════════════════
    static class CardDatabase
    {
        public static List<CardDef> Build() => new List<CardDef>
        {
            // ── HERO CARDS (player) ──
            new CardDef { Id="k1",  Name="Kazuma Satou",        Type=CardType.Hero,  Cost=2, Atk=2, Def=2, Hp=9,  Rarity=Rarity.R,   Char="kazuma",
                Effect="Luck Stat: on enter, draw 1. 30% chance to Steal 2 ATK on attack.",
                Tags=new List<string>{"Luck"}, EnterDraw=1, StealChance=0.3, StealAtk=2 },
            new CardDef { Id="k2",  Name="Kazuma — Thief Mode", Type=CardType.Hero,  Cost=3, Atk=3, Def=2, Hp=9,  Rarity=Rarity.SR,  Char="kazuma",
                Effect="Hand Steal each turn. Drain Touch: 2 direct dmg on attack.",
                Tags=new List<string>{"Luck"}, HandSteal=true, DrainOnAtk=2 },
            new CardDef { Id="a1",  Name="Aqua, Water Goddess", Type=CardType.Hero,  Cost=3, Atk=2, Def=3, Hp=12, Rarity=Rarity.SR,  Char="aqua",
                Effect="Holy: +3 dmg vs Undead/Demon. On enter: restore 4 HP.",
                Tags=new List<string>{"Holy"}, HolyBonus=3, EnterHeal=4 },
            new CardDef { Id="a2",  Name="Aqua — Arch Priest",  Type=CardType.Hero,  Cost=4, Atk=1, Def=5, Hp=14, Rarity=Rarity.SSR, Char="aqua",
                Effect="Taunt. Holy destroys Undead/Demon attackers. Heal 2 HP per turn.",
                Tags=new List<string>{"Holy","Taunt"}, HolyDestroy=true, EndHeal=2 },
            new CardDef { Id="m1",  Name="Megumin",             Type=CardType.Hero,  Cost=4, Atk=1, Def=1, Hp=8,  Rarity=Rarity.SR,  Char="megumin",
                Effect="Explosion: on enter, 6 direct damage. Then tapped.",
                Tags=new List<string>{"Explosion"}, EnterDirect=6, SelfTap=true },
            new CardDef { Id="m2",  Name="Megumin — Chuuni",    Type=CardType.Hero,  Cost=5, Atk=1, Def=1, Hp=9,  Rarity=Rarity.SSR, Char="megumin",
                Effect="EXPLOSION!!: 10 dmg to ALL enemies + direct. Collapses.",
                Tags=new List<string>{"Explosion"}, AoeExplode=true, SelfTap=true },
            new CardDef { Id="d1",  Name="Darkness (Lalatina)", Type=CardType.Hero,  Cost=3, Atk=1, Def=8, Hp=15, Rarity=Rarity.SR,  Char="darkness",
                Effect="Taunt. Takes no dmg from attacks 3 or less. Immune to spells.",
                Tags=new List<string>{"Taunt"}, SpellImmune=true, MinDmgThreshold=3 },
            new CardDef { Id="d2",  Name="Darkness — Crusader", Type=CardType.Hero,  Cost=4, Atk=2, Def=10,Hp=17, Rarity=Rarity.SSR, Char="darkness",
                Effect="Taunt. ATK 5 or less enemies deal 0. Gains +2 ATK when hit.",
                Tags=new List<string>{"Taunt"}, IronWall=5, EnrageAtk=2 },
            new CardDef { Id="w1",  Name="Wiz, Ice Witch",      Type=CardType.Hero,  Cost=3, Atk=4, Def=2, Hp=10, Rarity=Rarity.R,   Char="wiz",
                Effect="Undead: immune to Holy. Drain Touch: heals 2 HP on attack.",
                Tags=new List<string>{"Undead"}, DrainHeal=2 },
            new CardDef { Id="w2",  Name="Wiz — Lich Mage",     Type=CardType.Hero,  Cost=4, Atk=5, Def=3, Hp=11, Rarity=Rarity.SR,  Char="wiz",
                Effect="Undead. Bottomless Swamp: stun one enemy on enter.",
                Tags=new List<string>{"Undead"}, EnterStun=true },
            new CardDef { Id="y1",  Name="Yunyun",              Type=CardType.Hero,  Cost=3, Atk=4, Def=2, Hp=10, Rarity=Rarity.U,   Char="yunyun",
                Effect="Draw 2 on enter. +1 ATK per card in hand.",
                Tags=new List<string>(), EnterDraw=2, HandAtkBonus=true },
            new CardDef { Id="e1",  Name="Eris, Goddess",       Type=CardType.Hero,  Cost=2, Atk=1, Def=4, Hp=10, Rarity=Rarity.R,   Char="eris",
                Effect="Resurrection: once per game prevent death, restore 8 HP.",
                Tags=new List<string>{"Holy"}, ResurrectionShield=true },
            new CardDef { Id="vn1", Name="Vanir, Duke of Hell",  Type=CardType.Hero,  Cost=4, Atk=5, Def=4, Hp=12, Rarity=Rarity.SR,  Char="vanir",
                Effect="Foresight: reveals enemy's next card. Demon. 2 direct on enter.",
                Tags=new List<string>{"Demon"}, EnterDirect=2, Foresight=true },
            new CardDef { Id="mi1", Name="Kyouya Mitsurugi",     Type=CardType.Hero,  Cost=4, Atk=7, Def=2, Hp=10, Rarity=Rarity.R,   Char="kazuma",
                Effect="Pierce: ignores DEF. Gram: destroys enemy with HP 5 or less on attack.",
                Tags=new List<string>{"Pierce"}, GramDestroy=5 },
            new CardDef { Id="ch1", Name="Chris (Eris)",         Type=CardType.Hero,  Cost=2, Atk=3, Def=2, Hp=8,  Rarity=Rarity.U,   Char="eris",
                Effect="Thief: drain 1 mana per turn. Holy: +2 ATK vs Demon.",
                Tags=new List<string>{"Holy"}, ManaDrain=1, HolyBonus=2 },
            // ── ENEMY-ONLY HEROES ──
            new CardDef { Id="bld1", Name="Beldia's Horseman",   Type=CardType.Hero, Cost=3, Atk=5, Def=3, Hp=10, Rarity=Rarity.SR,
                Effect="Undead. Death Knight: destroys heroes with HP 4 or less when attacking.",
                Tags=new List<string>{"Undead","Demon"}, DeathKnightKill=4 },
            new CardDef { Id="bld2", Name="Skeleton General",    Type=CardType.Hero, Cost=2, Atk=3, Def=4, Hp=8,  Rarity=Rarity.R,
                Effect="Undead. Bone Shield: -1 damage from all sources.",
                Tags=new List<string>{"Undead"}, BoneShield=1 },
            new CardDef { Id="hns1", Name="Acid Slime Blob",     Type=CardType.Hero, Cost=2, Atk=3, Def=1, Hp=7,  Rarity=Rarity.U,
                Effect="Poison: deals 1 HP to player at end of every enemy turn.",
                Tags=new List<string>{"Demon"}, PoisonTick=1 },
            new CardDef { Id="hns2", Name="Hans's Spawn",        Type=CardType.Hero, Cost=3, Atk=4, Def=2, Hp=9,  Rarity=Rarity.SR,
                Effect="Demon. Splits into Acid Slime Blobs when destroyed.",
                Tags=new List<string>{"Demon"} },
            new CardDef { Id="syl1", Name="Chimera Arm",         Type=CardType.Hero, Cost=3, Atk=6, Def=2, Hp=8,  Rarity=Rarity.SR,
                Effect="Pierce. Heals boss 2 HP on attack.",
                Tags=new List<string>{"Demon"}, PierceAtk=true, HealBossOnAtk=2 },
            new CardDef { Id="syl2", Name="Sylvia's Familiar",   Type=CardType.Hero, Cost=2, Atk=3, Def=3, Hp=8,  Rarity=Rarity.R,
                Effect="Demon. Gains +1 ATK when boss HP below 15.",
                Tags=new List<string>{"Demon"} },
            new CardDef { Id="wlb1", Name="Flame Wolf",          Type=CardType.Hero, Cost=3, Atk=5, Def=2, Hp=9,  Rarity=Rarity.SR,
                Effect="Fire: deals +2 to Holy-tagged enemies.",
                Tags=new List<string>{"Demon"} },
            new CardDef { Id="wlb2", Name="Dark Flame Acolyte",  Type=CardType.Hero, Cost=2, Atk=4, Def=1, Hp=7,  Rarity=Rarity.R,
                Effect="On enter: 2 direct. Gains +3 ATK if Explosion was played this turn.",
                Tags=new List<string>{"Demon"}, EnterDirect=2, ExplosionBuff=3 },
            new CardDef { Id="vnr1", Name="Mask of Terror",      Type=CardType.Hero, Cost=3, Atk=4, Def=4, Hp=10, Rarity=Rarity.SR,
                Effect="Demon. Foresight: draws 1 from player hand on attack.",
                Tags=new List<string>{"Demon"} },
            new CardDef { Id="vnr2", Name="Vanir's Devotee",     Type=CardType.Hero, Cost=2, Atk=3, Def=3, Hp=8,  Rarity=Rarity.R,
                Effect="Demon. Gains +1 ATK per card in player's hand.",
                Tags=new List<string>{"Demon"} },
            new CardDef { Id="dk1",  Name="Demon King's Knight", Type=CardType.Hero, Cost=3, Atk=5, Def=3, Hp=11, Rarity=Rarity.SR,
                Effect="Taunt. Demon. Gains +2 DEF when boss HP below 15.",
                Tags=new List<string>{"Demon","Taunt"} },
            new CardDef { Id="dk2",  Name="Demon King's Mage",   Type=CardType.Hero, Cost=3, Atk=3, Def=2, Hp=8,  Rarity=Rarity.R,
                Effect="Demon. Dark Bolt: 3 direct damage to player on attack.",
                Tags=new List<string>{"Demon"}, DirectOnAtk=3 },
            // ── SPELLS ──
            new CardDef { Id="s1",  Name="EXPLOSION!!",          Type=CardType.Spell, Cost=4, Rarity=Rarity.SSR,
                Effect="Deal 8 direct damage. Megumin would be proud.",
                Tags=new List<string>{"Explosion"}, DirectDmg=8 },
            new CardDef { Id="s2",  Name="Aqua's Sacred Turn",   Type=CardType.Spell, Cost=2, Rarity=Rarity.R,
                Effect="Destroy one Undead or Demon enemy creature.",
                DestroyType=new List<string>{"Undead","Demon"} },
            new CardDef { Id="s3",  Name="Status Window",        Type=CardType.Spell, Cost=1, Rarity=Rarity.C,
                Effect="Draw 2 cards.", Draw=2 },
            new CardDef { Id="s4",  Name="Drain Touch",          Type=CardType.Spell, Cost=2, Rarity=Rarity.U,
                Effect="Restore 5 HP. Steal 2 mana from the enemy.", Heal=5, StealMana=2 },
            new CardDef { Id="s5",  Name="Goddess's Blessing",   Type=CardType.Spell, Cost=2, Rarity=Rarity.R,
                Effect="Give one ally +3 ATK and +2 DEF.", AtkBuff=3, DefBuff=2 },
            new CardDef { Id="s6",  Name="Cheat Skill: Activate",Type=CardType.Spell, Cost=3, Rarity=Rarity.SR,
                Effect="All your field creatures +2 ATK this turn.", AllAtkBuff=2 },
            new CardDef { Id="s7",  Name="Freeze!",              Type=CardType.Spell, Cost=2, Rarity=Rarity.U,
                Effect="Freeze one enemy — it skips its next attack.", FreezeOne=true },
            new CardDef { Id="s8",  Name="Lucky Draw",           Type=CardType.Spell, Cost=1, Rarity=Rarity.U,
                Effect="Draw 1. If Kazuma is on field, draw 2 (Luck bonus).", LuckyDraw=true },
            new CardDef { Id="s9",  Name="Wiz's Teleport",       Type=CardType.Spell, Cost=2, Rarity=Rarity.R,
                Effect="Return one enemy creature to the enemy's hand.", Bounce=true },
            new CardDef { Id="s10", Name="Holy Water Barrage",   Type=CardType.Spell, Cost=3, Rarity=Rarity.SR,
                Effect="Deal 5 dmg to all enemies. Undead/Demon take 8 instead.", FieldAoe=5, HolyAoe=8 },
            new CardDef { Id="s11", Name="Axel Party Quest",     Type=CardType.Spell, Cost=1, Rarity=Rarity.C,
                Effect="Restore 3 HP. Draw 1 card.", Heal=3, Draw=1 },
            new CardDef { Id="s12", Name="Level Up!",            Type=CardType.Spell, Cost=2, Rarity=Rarity.U,
                Effect="Give one ally +2 ATK and +2 DEF permanently.", AtkBuff=2, DefBuff=2, Permanent=true },
            new CardDef { Id="s13", Name="Dark Lightning",       Type=CardType.Spell, Cost=3, Rarity=Rarity.SR,
                Effect="Deal 6 direct damage.", DirectDmg=6 },
            new CardDef { Id="s14", Name="Poison Mist",          Type=CardType.Spell, Cost=2, Rarity=Rarity.R,
                Effect="Deal 2 damage to all player field heroes.", FieldAoePlayer=2 },
            new CardDef { Id="s15", Name="Demonic Restoration",  Type=CardType.Spell, Cost=2, Rarity=Rarity.U,
                Effect="Enemy heals 6 HP.", EnemyHeal=6 },
            // ── TRAPS ──
            new CardDef { Id="t1",  Name="Isekai Plot Armor",    Type=CardType.Trap, Cost=2, Rarity=Rarity.R,
                Effect="Block the next direct attack completely.", BlocksAtk=true },
            new CardDef { Id="t2",  Name="Dungeon Collapse",     Type=CardType.Trap, Cost=3, Rarity=Rarity.SR,
                Effect="Destroy all tapped enemy creatures.", DestroyTapped=true },
            new CardDef { Id="t3",  Name="Eris's Mercy",         Type=CardType.Trap, Cost=1, Rarity=Rarity.C,
                Effect="Restore 3 HP to your hero.", Heal=3 },
            new CardDef { Id="t4",  Name="Vanir's Curse",        Type=CardType.Trap, Cost=3, Rarity=Rarity.SR,
                Effect="Reduce all enemy creatures' ATK by 3.", DebuffAllAtk=3 },
            new CardDef { Id="t5",  Name="Darkness Taunts",      Type=CardType.Trap, Cost=2, Rarity=Rarity.U,
                Effect="Force enemy to attack Darkness. If absent, heal 4 HP.", ForceTaunt=true },
            new CardDef { Id="t6",  Name="Demonic Trap",         Type=CardType.Trap, Cost=2, Rarity=Rarity.R,
                Effect="Enemy disrupts one spell from player's hand." },
        };
    }

    // ══════════════════════════════════════════════════════════════
    //  CHARACTER DATABASE
    // ══════════════════════════════════════════════════════════════
    static class CharDatabase
    {
        public static List<CharDef> Build() => new List<CharDef>
        {
            new CharDef { Key="kazuma",   Name="Kazuma Satou",  Emoji="🗡",  Color=ConsoleColor.Green,
                Class="Adventurer · Thief",        Quote="I'm not greedy... I just want all the money and glory.",
                Hp=30, Passive="luckDraw",
                PassiveDesc="Draw 1 extra card per turn. 25% chance to dodge direct attacks.",
                SignatureSpell="Steal",
                DeckIds=new[]{"k1","k1","k2","k2","mi1","a1","w1","ch1","y1","e1","s3","s3","s4","s7","s8","s8","s11","s12","t1","t1","t3","t2","s5","s6"},
                DeckTags=new[]{"Steal","Freeze","Draw","Drain","Balanced"}, Difficulty="★★☆ Normal",
                Intro="A portal tears open... %s arrives in Axel, ready to exploit every situation!" },
            new CharDef { Key="aqua",     Name="Aqua",          Emoji="💧", Color=ConsoleColor.Cyan,
                Class="Arch Priest · Goddess",     Quote="I'm a goddess, you know! Show some respect!",
                Hp=35, Passive="sacredAura",
                PassiveDesc="Heal 1 HP at turn start. Holy cards cost 1 less mana.",
                SignatureSpell="Sacred Turn Undead Kill",
                DeckIds=new[]{"a1","a1","a2","a2","e1","ch1","ch1","d1","k1","w1","s2","s2","s3","s4","s5","s6","s6","s10","s11","s11","t1","t3","t3","t5"},
                DeckTags=new[]{"Holy","Heal","Anti-Undead","Support"}, Difficulty="★☆☆ Easy",
                Intro="Aqua declares herself party leader with absolutely no plan whatsoever!" },
            new CharDef { Key="megumin",  Name="Megumin",       Emoji="💥", Color=ConsoleColor.Red,
                Class="Arch Wizard · Crimson Demon",Quote="Explosion! That is the one and only magic I will ever use!",
                Hp=25, Passive="explosionObsessed",
                PassiveDesc="All Explosion cards deal +2 bonus damage. Start with Megumin in hand.",
                SignatureSpell="Explosion",
                DeckIds=new[]{"m1","m1","m2","m2","k1","a1","y1","ch1","w1","e1","s1","s1","s1","s3","s3","s5","s6","s7","s8","s11","t1","t2","t3","t4"},
                DeckTags=new[]{"Explosion","Burst","High Risk","AOE"}, Difficulty="★★★ Hard",
                Intro="%s dramatically poses and begins preparing the ultimate spell... EXPLOSION!!" },
            new CharDef { Key="darkness", Name="Darkness",      Emoji="🛡", Color=ConsoleColor.Yellow,
                Class="Crusader · Noble",           Quote="Bring your worst! I won't yield — mostly because I don't want to.",
                Hp=40, Passive="ironBody",
                PassiveDesc="Reduce all direct damage taken by 2. Start with Darkness on the field.",
                SignatureSpell="Decoy Shield",
                DeckIds=new[]{"d1","d1","d2","d2","a1","a2","k1","w1","e1","ch1","s4","s5","s6","s11","s11","s12","s3","t1","t1","t3","t3","t5","t5","s2"},
                DeckTags=new[]{"Tank","Taunt","Defense","Grind"}, Difficulty="★☆☆ Easy",
                Intro="%s marches forward in heavy armor. She completely missed the first three attacks." },
            new CharDef { Key="wiz",      Name="Wiz",           Emoji="🧊", Color=ConsoleColor.Magenta,
                Class="Lich · Ice Witch",           Quote="Even in death, I'll protect everyone with a smile.",
                Hp=28, Passive="undeadResilience",
                PassiveDesc="Immune to enemy Trap effects. Drain Touch heals +1 extra HP.",
                SignatureSpell="Bottomless Swamp",
                DeckIds=new[]{"w1","w1","w2","w2","vn1","k1","a1","m1","y1","ch1","s4","s4","s7","s7","s9","s9","s3","s5","s6","s10","s11","t2","t4","s12"},
                DeckTags=new[]{"Undead","Control","Stun","Bounce","Drain"}, Difficulty="★★☆ Normal",
                Intro="%s opens her magical shop, then accidentally stumbles into the battlefield." },
            new CharDef { Key="eris",     Name="Eris",          Emoji="🌸", Color=ConsoleColor.DarkYellow,
                Class="Goddess · Rogue",            Quote="Please don't tell anyone that Eris and Chris are the same person!",
                Hp=28, Passive="divineGrace",
                PassiveDesc="Resurrection Shield always active. Spells cost 1 less on odd turns.",
                SignatureSpell="Resurrection",
                DeckIds=new[]{"e1","e1","ch1","ch1","k1","k2","a1","d1","mi1","y1","s3","s3","s4","s5","s8","s8","s11","s12","s7","s9","t1","t1","t3","t3"},
                DeckTags=new[]{"Resurrection","Thief","Holy","Tricky"}, Difficulty="★★☆ Normal",
                Intro="%s appears in golden light — though she'd rather you forget which goddess she really is." },
            new CharDef { Key="yunyun",   Name="Yunyun",        Emoji="⚡", Color=ConsoleColor.DarkMagenta,
                Class="Arch Wizard · Crimson Demon",Quote="I want a friend who will celebrate my birthday with me...",
                Hp=28, Passive="advancedMagic",
                PassiveDesc="Draw 2 extra at game start. Hand-size ATK bonus applies to ALL heroes.",
                SignatureSpell="Light of Saber",
                DeckIds=new[]{"y1","y1","m1","a1","w1","w2","k1","ch1","vn1","e1","s1","s3","s3","s5","s6","s7","s10","s10","s11","s12","s8","s8","t2","t4"},
                DeckTags=new[]{"Draw","Spell","Hand-Size","AOE"}, Difficulty="★★★ Hard",
                Intro="%s arrives alone, as always. But maybe today she'll make a friend... or destroy the boss." },
            new CharDef { Key="chris",    Name="Chris",         Emoji="🗡", Color=ConsoleColor.DarkGreen,
                Class="Thief · Agile Support",     Quote="If it looks valuable, I probably already took it.",
                Hp=29, Passive="thiefInstinct",
                PassiveDesc="At the start of your turn, draw 1 extra card if the enemy still has cards in hand.",
                SignatureSpell="Steal",
                DeckIds=new[]{"ch1","ch1","k1","k2","e1","e1","a1","y1","s3","s4","s5","s7","s8","s8","s11","s12","t1","t3","t3","t5","w1","mi1","d1","s2"},
                DeckTags=new[]{"Steal","Tempo","Holy","Utility"}, Difficulty="★★☆ Normal",
                Intro="%s flips into position with a grin, already plotting the cleanest theft in Axel." },
            new CharDef { Key="mitsurugi",Name="Mitsurugi",     Emoji="⚔", Color=ConsoleColor.Blue,
                Class="Holy Swordsman",            Quote="Gram and I will cut through evil together.",
                Hp=34, Passive="swordSaint",
                PassiveDesc="At the start of your turn, your strongest ally gains +1 ATK.",
                SignatureSpell="Light of Saber",
                DeckIds=new[]{"mi1","mi1","e1","a1","d1","k1","k2","ch1","s2","s3","s5","s6","s7","s8","s10","s11","s12","t1","t2","t3","w1","y1","a2","d2"},
                DeckTags=new[]{"Pierce","Holy","Midrange","Buff"}, Difficulty="★★☆ Normal",
                Intro="%s draws Gram with perfect form and calls for a righteous duel." },
            new CharDef { Key="arue",     Name="Arue",          Emoji="📖", Color=ConsoleColor.DarkRed,
                Class="Crimson Demon · Storyteller", Quote="This battle will make for a wonderful chapter.",
                Hp=27, Passive="dramaticNarration",
                PassiveDesc="Explosion-tagged spells cost 1 less mana.",
                SignatureSpell="Shining Eruption",
                DeckIds=new[]{"w1","y1","m1","m2","a1","ch1","vn1","s1","s1","s3","s5","s6","s7","s8","s10","s11","s12","t2","t4","k1","e1","mi1","d1","a2"},
                DeckTags=new[]{"Explosion","Spell","Burst","Flavor"}, Difficulty="★★★ Hard",
                Intro="%s dramatically narrates the battlefield as if destiny already chose her ending." },
        };
    }

    // ══════════════════════════════════════════════════════════════
    //  ENEMY DATABASE
    // ══════════════════════════════════════════════════════════════
    static class EnemyDatabase
    {
        public static List<EnemyDef> Build() => new List<EnemyDef>
        {
            new EnemyDef { Key="demonking", Name="Demon King",             Emoji="👺", Color=ConsoleColor.Magenta,
                Class="Overlord · Supreme Evil", Hp=30, Difficulty="★★☆ Normal",
                Passive="darkDomination",
                PassiveDesc="All generals gain +1 ATK every odd turn. Immune to instant-kill.",
                SignatureSpell="Royal Calamity",
                Desc="The supreme overlord. Stop him early before his army overwhelms you.",
                DeckIds=new[]{"dk1","dk1","dk2","dk2","vn1","vn1","d2","m2","a2","w2","s1","s2","s6","s7","s9","s10","s4","s5","t2","t4","t1","s3","s8","s13"},
                DeckTags=new[]{"Demon","Taunt","Dark Magic","Escalation"} },
            new EnemyDef { Key="beldia",    Name="Beldia the Dullahan",    Emoji="💀", Color=ConsoleColor.Cyan,
                Class="Dullahan · Death Knight", Hp=28, Difficulty="★★☆ Normal",
                Passive="headlessCharge",
                PassiveDesc="Heroes with ATK < 4 risk instant death when attacking.",
                SignatureSpell="Death Curse",
                Desc="The headless death knight. Send only your strongest heroes.",
                DeckIds=new[]{"bld1","bld1","bld2","bld2","dk1","dk2","w2","a2","vn1","mi1","s10","s2","s6","s7","s13","t2","t4","t6","s3","s9","s4","s14","t1","s15"},
                DeckTags=new[]{"Undead","Death","Holy-Weakness","Armored"} },
            new EnemyDef { Key="hans",      Name="Hans the Poison Slime",  Emoji="☣",  Color=ConsoleColor.Green,
                Class="Poison Slime · General", Hp=26, Difficulty="★☆☆ Easy",
                Passive="toxicAura",
                PassiveDesc="Your party loses 1 HP per hero on field each enemy turn.",
                SignatureSpell="Poison Mist",
                Desc="Rush him down before the poison overwhelms you!",
                DeckIds=new[]{"hns1","hns1","hns2","hns2","dk1","dk2","syl2","vn1","bld2","w1","s14","s14","s13","s6","s15","t6","t4","s7","s3","s9","s4","s5","t2","s10"},
                DeckTags=new[]{"Poison","Slime","Attrition","Toxic"} },
            new EnemyDef { Key="sylvia",    Name="Sylvia the Chimera",     Emoji="🐉", Color=ConsoleColor.Magenta,
                Class="Chimera · General", Hp=32, Difficulty="★★★ Hard",
                Passive="absorption",
                PassiveDesc="50% chance spells heal her 2 HP instead of dealing damage.",
                SignatureSpell="Chimera Fusion",
                Desc="Focus on physical combat — avoid spells!",
                DeckIds=new[]{"syl1","syl1","syl2","syl2","dk1","dk2","bld1","vn1","hns1","wlb1","s6","s7","s13","s14","s15","t4","t6","s9","s3","s10","s4","t2","s5","s8"},
                DeckTags=new[]{"Chimera","Spell-Reflect","Physical","Tank"} },
            new EnemyDef { Key="wolbach",   Name="Wolbach the Dark Flame", Emoji="🔥", Color=ConsoleColor.DarkYellow,
                Class="Goddess · Dark Flame", Hp=28, Difficulty="👑 Boss",
                Passive="darkFlames",
                PassiveDesc="When any Explosion card is played, she gains +1 ATK until end of turn.",
                SignatureSpell="Cursed Lightning",
                Desc="Using Explosions empowers her! Avoid them.",
                DeckIds=new[]{"wlb1","wlb1","wlb2","wlb2","dk1","dk2","syl1","hns1","vn1","bld2","s1","s13","s6","s14","s7","t4","t6","s3","s9","s10","s4","t2","s5","s15"},
                DeckTags=new[]{"Fire","Counter-Explosion","Dark","Flame"} },
            new EnemyDef { Key="vanir",     Name="Vanir, Duke of Hell",    Emoji="🎭", Color=ConsoleColor.DarkMagenta,
                Class="Duke of Hell · Foresight Mask", Hp=28, Difficulty="💀 Nightmare",
                Passive="foresightMastery",
                PassiveDesc="Generals gain +1 ATK per 3 cards you hold. Keep your hand lean!",
                SignatureSpell="Foresee Outcome",
                Desc="He punishes large hands. Stay lean and rush him down fast.",
                DeckIds=new[]{"vnr1","vnr1","vnr2","vnr2","vn1","dk1","dk2","bld1","wlb1","syl1","s7","s9","s13","s6","s14","s15","t6","t4","t2","s3","s10","s4","s5","s8"},
                DeckTags=new[]{"Foresight","Hand-Punish","Demon","Control"} },
            new EnemyDef { Key="serena",    Name="Serena",                Emoji="⛪", Color=ConsoleColor.White,
                Class="Regina Priestess · Fanatic Judge", Hp=31, Difficulty="★★★ Hard",
                Passive="reginaAuthority",
                PassiveDesc="Every even turn, Serena restores 2 HP through Regina's authority.",
                SignatureSpell="Divine Retribution",
                Desc="Sustained holy pressure and strict control. Beat her before the healing snowballs.",
                DeckIds=new[]{"e1","a2","ch1","dk1","dk2","vn1","s2","s3","s4","s5","s6","s10","s11","s12","t1","t3","t4","bld1","bld2","w2","mi1","s13","s14","s15"},
                DeckTags=new[]{"Holy","Healing","Control","Punish"} },
            new EnemyDef { Key="destroyer", Name="Destroyer",             Emoji="🏰", Color=ConsoleColor.Gray,
                Class="Mobile Fortress · Ancient Weapon", Hp=36, Difficulty="👑 Boss",
                Passive="annihilationCore",
                PassiveDesc="Every even turn, the core cannon deals 2 direct damage to you.",
                SignatureSpell="Annihilation Cannon",
                Desc="A brutal siege boss that pressures you even when its field is empty.",
                DeckIds=new[]{"dk1","dk1","dk2","syl1","syl2","vn1","wlb1","bld1","s6","s7","s9","s10","s13","s14","s15","t2","t4","t6","w2","a2","m2","d2","hns2","vnr1"},
                DeckTags=new[]{"Boss","Artillery","Attrition","Demon"} },
            new EnemyDef { Key="hoost",     Name="Hoost",                 Emoji="❄", Color=ConsoleColor.Cyan,
                Class="Winter Devil · Contract Fiend", Hp=30, Difficulty="★★★ Hard",
                Passive="winterCurse",
                PassiveDesc="At the start of each enemy turn, Hoost freezes one of your ready heroes.",
                SignatureSpell="Infernal Contract",
                Desc="If your field gets locked down, Hoost will take over the pace of the match.",
                DeckIds=new[]{"w2","w2","vn1","bld2","dk2","s7","s7","s9","s10","s13","s14","s15","t4","t6","hns1","hns2","wlb2","syl2","a2","m2","d2","s3","s4","s5"},
                DeckTags=new[]{"Ice","Freeze","Tempo","Control"} },
            new EnemyDef { Key="arnes",     Name="Arnes",                 Emoji="🔥", Color=ConsoleColor.Red,
                Class="Jealous Flame Demon", Hp=29, Difficulty="★★☆ Normal",
                Passive="jealousFlame",
                PassiveDesc="At the start of each enemy turn, your field takes 1 flame damage each.",
                SignatureSpell="Inferno",
                Desc="Arnes constantly chips your board and finishes weak heroes with fire pressure.",
                DeckIds=new[]{"wlb1","wlb2","vn1","hns1","dk1","dk2","s1","s6","s7","s13","s14","s15","t4","t6","syl1","bld2","m2","a2","w2","s3","s4","s5","s8","s10"},
                DeckTags=new[]{"Fire","Chip Damage","Demon","Aggro"} },
        };
    }

    // ══════════════════════════════════════════════════════════════
    //  ENTRY POINT
    // ══════════════════════════════════════════════════════════════
    class Program
    {
        static void Main(string[] args)
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;
            try
            {
                Console.Title = "KonoSuba TCG — God's Blessing on This Wonderful World";
            }
            catch
            {
            }
            try
            {
                GameEngine engine = new GameEngine();
                engine.Run();
            }
            catch (Exception ex)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"\n  [FATAL] Unexpected error: {ex.Message}");
                Console.WriteLine(ex.StackTrace);
                Console.ResetColor();
                Console.WriteLine("\n  Press ENTER to exit...");
                Console.ReadLine();
            }
        }
    }
}
