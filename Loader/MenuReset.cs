// ============================================================================
//  MenuReset.cs: главное меню загрузилось, от прошлого сейва в моде ничего не остаётся.
//  Переход мода (в бой, в Атриум, в Зал) идёт корутинами и ждёт комнату до 25 секунд. Если выйти в меню посреди него,
//  раньше он доживал своё уже в следующем сейве: признаки busy и returning глушили двери и окно снаряжения,
//  а в конце ожидания мод «выходил» из комнаты и выгружал бандл, хотя игрок уже зашёл заново.
//  menuTicket: номер выхода в меню. Переход, начатый до него, видит другой номер и заканчивается, ничего не трогая.
// ============================================================================
namespace SymphonyLoader
{
    public partial class Plugin
    {
        int menuTicket;

        // Зовётся после EndSession("main menu"): забег и сессия уже сняты
        void MenuReset()
        {
            menuTicket++;
            if (busy || returning || leaving || inRoom || currentFight != null)
                Logger.LogInfo("Menu: state left by the last save is cleared (busy " + busy + ", returning " + returning + ", leaving " + leaving
                    + ", in a room " + inRoom + ", fight " + (currentFight != null ? currentFight.Name : "none") + ")");
            CloseGearWindow("main menu");
            ClosePick("main menu");
            ClearFight();   // и leaving
            busy = false; returning = false; inRoom = false; leavingMod = false;
            fallRescue = false; cutReturn = false; keepFlies = false; resumeStarting = false; doorNextUsed = false;
            curScene = null; pendingSpawn = null; fade = 0f;
            FastEntryEnd();
        }
    }
}
