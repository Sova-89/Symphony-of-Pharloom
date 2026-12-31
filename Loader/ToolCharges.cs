// ============================================================================
//  ToolCharges.cs: заряды инструментов в пантеоне переходят из боя в бой, как здоровье и шёлк.
//  Между боями мод возвращает сейв к виду на входе (Session.cs), а заряды лежат в сейве, поэтому раньше после каждого
//  босса они снова были полными. Теперь остаток запоминается до возврата сейва и ставится обратно после него.
//  Пополняются заряды там же, где лечение: в комнате отдыха («+» в списке пантеона), и в конце забега.
//  Кто зовёт: NextInSequence (Pantheon.cs). Забеги Encore идут той же дорогой.
// ============================================================================
using System.Collections.Generic;

namespace SymphonyLoader
{
    public partial class Plugin
    {
        /// Остаток после боя: заряды инструментов и состояние фляг (запас и разбитая бутылка).
        internal sealed class ToolCharges
        {
            internal readonly Dictionary<string, int> Left = new Dictionary<string, int>();
            internal readonly Dictionary<string, ToolItemLiquidsData.Data> Liquids = new Dictionary<string, ToolItemLiquidsData.Data>();
        }

        /// Запоминает остаток. Звать до RestoreSnapshot.
        internal static ToolCharges TakeCharges(PlayerData pd)
        {
            var c = new ToolCharges();
            // GetToolData, а не сам список: в бою-воспоминании игра тратит отдельные заряды (toolAmountsOverride),
            // а в списке сейва в это время лежат те, с которыми герой туда вошёл. С флягами так же.
            foreach (var e in pd.Tools.Enumerate()) c.Left[e.Key] = pd.GetToolData(e.Key).AmountLeft;
            foreach (var e in (pd.ToolLiquidsOverride ?? pd.ToolLiquids).Enumerate()) c.Liquids[e.Key] = e.Value;
            return c;
        }

        /// Ставит остаток обратно. Звать после RestoreSnapshot. Возвращает, что изменилось: «имя осталось/было».
        internal static List<string> GiveCharges(PlayerData pd, ToolCharges c)
        {
            var changed = new List<string>();
            foreach (var e in c.Left)
            {
                ToolItemsData.Data now = pd.GetToolData(e.Key);
                if (!now.IsUnlocked || now.AmountLeft == e.Value) continue;
                changed.Add(e.Key + " " + e.Value + "/" + now.AmountLeft);
                now.AmountLeft = e.Value;
                pd.SetToolData(e.Key, now);
            }
            foreach (var e in c.Liquids)
            {
                if (Equals(pd.ToolLiquids.GetData(e.Key), e.Value)) continue;
                pd.ToolLiquids.SetData(e.Key, e.Value);
                changed.Add(e.Key + " flask");
            }
            return changed;
        }
    }
}
