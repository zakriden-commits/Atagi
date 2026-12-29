// ============================================================
//  Atagi Local — твой локальный SA-MP / open.mp сервер
//  GTA San Andreas + SA-MP 0.3.7 (Pawn), gamemode с нуля.
//
//  Команды (только RCON-админ):
//    /money, /setmoney, /givemoney  — деньги
//    /invis                         — невидимка
//    /fly                           — полёт (джетпак)
//    /god                           — бессмертие
//    /tp, /goto, /bring, /ls /sf /lv — телепорты
//    /heal /armour /weapon /veh /repair
//    /kick /ban /time /weather /announce
//
//  Как получить админа: в игре введи
//    /rcon login ТВОЙ_ПАРОЛЬ_ИЗ_config.json (open.mp) или server.cfg (SA-MP)
// ============================================================

#define NO_TAGS
#include <open.mp>

#define INVIS_WORLD 999
#define MAX_MONEY_GIVE 2000000000

// ------------------------------------------------------------
//  Состояние игроков
// ------------------------------------------------------------
new bool:g_Invisible[MAX_PLAYERS];
new bool:g_God[MAX_PLAYERS];
new bool:g_Fly[MAX_PLAYERS];

// ------------------------------------------------------------
//  Утилиты
// ------------------------------------------------------------
stock IsAdmin(playerid)
{
    return IsPlayerRconAdmin(playerid);
}

stock Denied(playerid)
{
    SendClientMessage(playerid, 0xFF0000FF, "Нет доступа. Сначала: /rcon login <пароль из server.cfg>");
    return 1;
}

stock AdminMsg(playerid, const text[])
{
    SendClientMessage(playerid, 0x33AA33FF, text);
    return 1;
}

// Разбор аргументов: возвращает токен, idx сдвигается за него
stock strtok(const string[], &index)
{
    new length = strlen(string);
    while (index < length && string[index] <= ' ') index++;
    new pos = index;
    while (index < length && string[index] > ' ') index++;
    new token[128];
    strmid(token, string, pos, index, sizeof(token));
    return token;
}

// Остаток строки начиная с idx (для /announce и причин)
stock strrest(const string[], index, output[], size)
{
    new length = strlen(string);
    while (index < length && string[index] <= ' ') index++;
    strmid(output, string, index, length, size);
    return output[0];
}

stock ToggleInvisible(playerid)
{
    g_Invisible[playerid] = !g_Invisible[playerid];
    if (g_Invisible[playerid])
    {
        // Классический способ SA-MP: другой виртуальный мир.
        // Игроков из мира 0 тебя не видят (и ты не видишь их — это плата).
        SetPlayerVirtualWorld(playerid, INVIS_WORLD);
        AdminMsg(playerid, "[Atagi] Невидимка: ВКЛ. Тебя не видно в обычном мире.");
    }
    else
    {
        SetPlayerVirtualWorld(playerid, 0);
        AdminMsg(playerid, "[Atagi] Невидимка: ВЫКЛ.");
    }
}

stock ToggleFly(playerid)
{
    g_Fly[playerid] = !g_Fly[playerid];
    if (g_Fly[playerid])
    {
        GivePlayerWeapon(playerid, 46, 1); // джетпак
        SetPlayerSpecialAction(playerid, SPECIAL_ACTION_USE_JETPACK);
        AdminMsg(playerid, "[Atagi] Полёт: ВКЛ. Вверх/вниз — пробел и Ctrl, направление — WASD.");
    }
    else
    {
        RemovePlayerWeapon(playerid, 46);
        SetPlayerSpecialAction(playerid, SPECIAL_ACTION_NONE);
        AdminMsg(playerid, "[Atagi] Полёт: ВЫКЛ.");
    }
}

stock TeleportToPlayer(playerid, target)
{
    new Float:x, Float:y, Float:z, Float:a;
    GetPlayerPos(target, x, y, z);
    GetPlayerFacingAngle(target, a);
    SetPlayerPos(playerid, x + 2.0, y + 2.0, z + 1.0);
    SetPlayerFacingAngle(playerid, a);
    AdminMsg(playerid, "[Atagi] Телепорт выполнен.");
}

stock SendAdminHelp(playerid)
{
    SendClientMessage(playerid, 0x33AA33FF, "=== Atagi Local: админ-команды ===");
    SendClientMessage(playerid, 0xFFFFFFFF, "/money [сумма]         - дать себе деньги");
    SendClientMessage(playerid, 0xFFFFFFFF, "/setmoney [сумма]      - установить себе деньги");
    SendClientMessage(playerid, 0xFFFFFFFF, "/givemoney [id] [сумма]- дать деньги игроку");
    SendClientMessage(playerid, 0xFFFFFFFF, "/invis                 - невидимка вкл/выкл");
    SendClientMessage(playerid, 0xFFFFFFFF, "/fly                   - полёт вкл/выкл");
    SendClientMessage(playerid, 0xFFFFFFFF, "/god                   - бессмертие вкл/выкл");
    SendClientMessage(playerid, 0xFFFFFFFF, "/tp [x] [y] [z]        - телепорт по координатам");
    SendClientMessage(playerid, 0xFFFFFFFF, "/tp [id] /goto [id]    - телепорт к игроку");
    SendClientMessage(playerid, 0xFFFFFFFF, "/bring [id]            - притянуть игрока к себе");
    SendClientMessage(playerid, 0xFFFFFFFF, "/ls /sf /lv            - телепорт в город");
    SendClientMessage(playerid, 0xFFFFFFFF, "/heal /armour /repair  - здоровье / броня / ремонт авто");
    SendClientMessage(playerid, 0xFFFFFFFF, "/weapon [id] [ammo]    - оружие (напр. /weapon 24 999)");
    SendClientMessage(playerid, 0xFFFFFFFF, "/veh [model]           - создать транспорт (напр. /veh 411)");
    SendClientMessage(playerid, 0xFFFFFFFF, "/time [час] /weather [id]");
    SendClientMessage(playerid, 0xFFFFFFFF, "/announce [текст]      - сообщение всем");
    SendClientMessage(playerid, 0xFFFFFFFF, "/kick [id] /ban [id]   - кик / бан");
}

// ------------------------------------------------------------
//  Gamemode
// ------------------------------------------------------------
public OnGameModeInit()
{
    SetGameModeText("Atagi Local");
    ShowPlayerMarkers(0);
    DisableInteriorEnterExits();
    // Точка спавна: центр Лос-Сантоса
    AddPlayerClass(0, 1684.0, 2193.0, 10.8, 0.0, 0, 0, 0, 0, 0, 0);
    return 1;
}

public OnGameModeExit()
{
    return 1;
}

public OnPlayerConnect(playerid)
{
    g_Invisible[playerid] = false;
    g_God[playerid] = false;
    g_Fly[playerid] = false;

    SendClientMessage(playerid, 0x33AA33FF, "Добро пожаловать на Atagi Local!");
    SendClientMessage(playerid, 0xFFFFFFFF, "Админ: /rcon login <пароль из server.cfg>, затем /help");
    GivePlayerMoney(playerid, 10000);
    return 1;
}

public OnPlayerDisconnect(playerid, reason)
{
    return 1;
}

public OnPlayerSpawn(playerid)
{
    if (g_Invisible[playerid])
    {
        SetPlayerVirtualWorld(playerid, INVIS_WORLD);
    }
    else
    {
        SetPlayerVirtualWorld(playerid, 0);
    }
    SetPlayerHealth(playerid, 100.0);
    SetPlayerArmour(playerid, 100.0);
    return 1;
}

public OnPlayerTakeDamage(playerid, issuerid, Float:amount, weaponid, bodypart)
{
    // В god-mode любой урон игнорируем
    if (g_God[playerid]) return 0;
    return 1;
}

// ------------------------------------------------------------
//  Команды
// ------------------------------------------------------------
public OnPlayerCommandText(playerid, cmdtext[])
{
    new cmd[128], idx;
    cmd = strtok(cmdtext, idx);

    // ---------- /help ----------
    if (strcmp(cmd, "/help", true) == 0)
    {
        if (!IsAdmin(playerid)) return Denied(playerid);
        SendAdminHelp(playerid);
        return 1;
    }

    // Остальные команды — только админу
    if (!IsAdmin(playerid))
    {
        // /help уже обработан выше; здесь отсекаем остальные админ-команды.
        // Если это не наша команда — пропускаем дальше (return 0).
        if (strcmp(cmd, "/money", true) == 0 || strcmp(cmd, "/setmoney", true) == 0 ||
            strcmp(cmd, "/givemoney", true) == 0 || strcmp(cmd, "/invis", true) == 0 ||
            strcmp(cmd, "/fly", true) == 0 || strcmp(cmd, "/god", true) == 0 ||
            strcmp(cmd, "/tp", true) == 0 || strcmp(cmd, "/goto", true) == 0 ||
            strcmp(cmd, "/bring", true) == 0 || strcmp(cmd, "/ls", true) == 0 ||
            strcmp(cmd, "/sf", true) == 0 || strcmp(cmd, "/lv", true) == 0 ||
            strcmp(cmd, "/heal", true) == 0 || strcmp(cmd, "/armour", true) == 0 ||
            strcmp(cmd, "/weapon", true) == 0 || strcmp(cmd, "/veh", true) == 0 ||
            strcmp(cmd, "/repair", true) == 0 || strcmp(cmd, "/kick", true) == 0 ||
            strcmp(cmd, "/ban", true) == 0 || strcmp(cmd, "/time", true) == 0 ||
            strcmp(cmd, "/weather", true) == 0 || strcmp(cmd, "/announce", true) == 0)
        {
            return Denied(playerid);
        }
        return 0;
    }

    // ---------- /money ----------
    if (strcmp(cmd, "/money", true) == 0)
    {
        new s[128];
        s = strtok(cmdtext, idx);
        if (!s[0]) { SendClientMessage(playerid, 0xFFFFFFFF, "Использование: /money [сумма]"); return 1; }
        new amount = strval(s);
        if (amount <= 0) { SendClientMessage(playerid, 0xFF0000FF, "Сумма должна быть больше 0"); return 1; }
        if (amount > MAX_MONEY_GIVE) amount = MAX_MONEY_GIVE;
        GivePlayerMoney(playerid, amount);
        new msg[128];
        format(msg, sizeof(msg), "[Atagi] Ты выдал себе $%d", amount);
        AdminMsg(playerid, msg);
        return 1;
    }

    // ---------- /setmoney ----------
    if (strcmp(cmd, "/setmoney", true) == 0)
    {
        new s[128];
        s = strtok(cmdtext, idx);
        if (!s[0]) { SendClientMessage(playerid, 0xFFFFFFFF, "Использование: /setmoney [сумма]"); return 1; }
        new amount = strval(s);
        ResetPlayerMoney(playerid);
        GivePlayerMoney(playerid, amount);
        new msg[128];
        format(msg, sizeof(msg), "[Atagi] Твои деньги теперь: $%d", amount);
        AdminMsg(playerid, msg);
        return 1;
    }

    // ---------- /givemoney ----------
    if (strcmp(cmd, "/givemoney", true) == 0)
    {
        new s1[128];
        s1 = strtok(cmdtext, idx);
        new s2[128];
        s2 = strtok(cmdtext, idx);
        if (!s1[0] || !s2[0]) { SendClientMessage(playerid, 0xFFFFFFFF, "Использование: /givemoney [id] [сумма]"); return 1; }
        new target = strval(s1);
        if (!IsPlayerConnected(target)) { SendClientMessage(playerid, 0xFF0000FF, "Игрок не найден"); return 1; }
        new amount = strval(s2);
        if (amount <= 0) { SendClientMessage(playerid, 0xFF0000FF, "Сумма должна быть больше 0"); return 1; }
        if (amount > MAX_MONEY_GIVE) amount = MAX_MONEY_GIVE;
        GivePlayerMoney(target, amount);
        new msg[128];
        format(msg, sizeof(msg), "[Atagi] Ты выдал $%d игроку %d", amount, target);
        AdminMsg(playerid, msg);
        return 1;
    }

    // ---------- /invis ----------
    if (strcmp(cmd, "/invis", true) == 0 || strcmp(cmd, "/invisible", true) == 0)
    {
        ToggleInvisible(playerid);
        return 1;
    }

    // ---------- /fly ----------
    if (strcmp(cmd, "/fly", true) == 0)
    {
        ToggleFly(playerid);
        return 1;
    }

    // ---------- /god ----------
    if (strcmp(cmd, "/god", true) == 0)
    {
        g_God[playerid] = !g_God[playerid];
        new msg[64];
        if (g_God[playerid])
            format(msg, sizeof(msg), "[Atagi] God-mode: ВКЛ");
        else
            format(msg, sizeof(msg), "[Atagi] God-mode: ВЫКЛ");
        AdminMsg(playerid, msg);
        if (g_God[playerid]) SetPlayerHealth(playerid, 100.0);
        return 1;
    }

    // ---------- /tp ----------
    if (strcmp(cmd, "/tp", true) == 0)
    {
        new a1[128];
        a1 = strtok(cmdtext, idx);
        if (!a1[0]) { SendClientMessage(playerid, 0xFFFFFFFF, "Использование: /tp [x] [y] [z]  или  /tp [id]"); return 1; }
        new a2[128];
        a2 = strtok(cmdtext, idx);
        if (a2[0])
        {
            new a3[128];
            a3 = strtok(cmdtext, idx);
            if (!a3[0]) { SendClientMessage(playerid, 0xFFFFFFFF, "Нужно три координаты: /tp [x] [y] [z]"); return 1; }
            SetPlayerPos(playerid, floatstr(a1), floatstr(a2), floatstr(a3));
            SetPlayerInterior(playerid, 0);
            AdminMsg(playerid, "[Atagi] Телепорт по координатам выполнен.");
        }
        else
        {
            new target = strval(a1);
            if (!IsPlayerConnected(target)) { SendClientMessage(playerid, 0xFF0000FF, "Игрок не найден"); return 1; }
            TeleportToPlayer(playerid, target);
        }
        return 1;
    }

    // ---------- /goto ----------
    if (strcmp(cmd, "/goto", true) == 0)
    {
        new s[128];
        s = strtok(cmdtext, idx);
        if (!s[0]) { SendClientMessage(playerid, 0xFFFFFFFF, "Использование: /goto [id]"); return 1; }
        new target = strval(s);
        if (!IsPlayerConnected(target)) { SendClientMessage(playerid, 0xFF0000FF, "Игрок не найден"); return 1; }
        TeleportToPlayer(playerid, target);
        return 1;
    }

    // ---------- /bring ----------
    if (strcmp(cmd, "/bring", true) == 0)
    {
        new s[128];
        s = strtok(cmdtext, idx);
        if (!s[0]) { SendClientMessage(playerid, 0xFFFFFFFF, "Использование: /bring [id]"); return 1; }
        new target = strval(s);
        if (!IsPlayerConnected(target)) { SendClientMessage(playerid, 0xFF0000FF, "Игрок не найден"); return 1; }
        new Float:x, Float:y, Float:z, Float:a;
        GetPlayerPos(playerid, x, y, z);
        GetPlayerFacingAngle(playerid, a);
        SetPlayerPos(target, x + 2.0, y + 2.0, z + 1.0);
        SetPlayerFacingAngle(target, a);
        AdminMsg(playerid, "[Atagi] Игрок притянут к тебе.");
        return 1;
    }

    // ---------- /ls /sf /lv ----------
    if (strcmp(cmd, "/ls", true) == 0)
    {
        SetPlayerPos(playerid, 1684.0, 2193.0, 10.8);
        SetPlayerInterior(playerid, 0);
        AdminMsg(playerid, "[Atagi] Ты в Лос-Сантосе.");
        return 1;
    }
    if (strcmp(cmd, "/sf", true) == 0)
    {
        SetPlayerPos(playerid, -1462.0, 2605.0, 15.8);
        SetPlayerInterior(playerid, 0);
        AdminMsg(playerid, "[Atagi] Ты в Сан-Фиерро.");
        return 1;
    }
    if (strcmp(cmd, "/lv", true) == 0)
    {
        SetPlayerPos(playerid, 1699.0, 1437.0, 10.7);
        SetPlayerInterior(playerid, 0);
        AdminMsg(playerid, "[Atagi] Ты в Лас-Вентурасе.");
        return 1;
    }

    // ---------- /heal /armour /repair ----------
    if (strcmp(cmd, "/heal", true) == 0)
    {
        SetPlayerHealth(playerid, 100.0);
        AdminMsg(playerid, "[Atagi] HP восстановлено.");
        return 1;
    }
    if (strcmp(cmd, "/armour", true) == 0)
    {
        SetPlayerArmour(playerid, 100.0);
        AdminMsg(playerid, "[Atagi] Броня выдана.");
        return 1;
    }
    if (strcmp(cmd, "/repair", true) == 0)
    {
        new veh = GetPlayerVehicleID(playerid);
        if (!veh) { SendClientMessage(playerid, 0xFF0000FF, "Ты не в транспорте"); return 1; }
        RepairVehicle(veh);
        AdminMsg(playerid, "[Atagi] Транспорт отремонтирован.");
        return 1;
    }

    // ---------- /weapon ----------
    if (strcmp(cmd, "/weapon", true) == 0)
    {
        new s1[128];
        s1 = strtok(cmdtext, idx);
        new s2[128];
        s2 = strtok(cmdtext, idx);
        if (!s1[0]) { SendClientMessage(playerid, 0xFFFFFFFF, "Использование: /weapon [id] [патроны], напр. /weapon 24 999"); return 1; }
        new wid = strval(s1);
        new ammo = s2[0] ? strval(s2) : 999;
        if (wid < 22 || wid > 46) { SendClientMessage(playerid, 0xFF0000FF, "ID оружия: 22-46"); return 1; }
        GivePlayerWeapon(playerid, wid, ammo);
        AdminMsg(playerid, "[Atagi] Оружие выдано.");
        return 1;
    }

    // ---------- /veh ----------
    if (strcmp(cmd, "/veh", true) == 0)
    {
        new s[128];
        s = strtok(cmdtext, idx);
        if (!s[0]) { SendClientMessage(playerid, 0xFFFFFFFF, "Использование: /veh [model], напр. /veh 411"); return 1; }
        new model = strval(s);
        if (model < 400 || model > 611) { SendClientMessage(playerid, 0xFF0000FF, "ID транспорта: 400-611"); return 1; }
        new Float:x, Float:y, Float:z, Float:rot;
        GetPlayerPos(playerid, x, y, z);
        GetPlayerFacingAngle(playerid, rot);
        new veh = CreateVehicle(model, x + 5.0, y + 5.0, z, rot, 1, 1, 60000);
        PutPlayerInVehicle(playerid, veh, 0);
        AdminMsg(playerid, "[Atagi] Транспорт создан. /repair чинит его.");
        return 1;
    }

    // ---------- /time /weather ----------
    if (strcmp(cmd, "/time", true) == 0)
    {
        new s[128];
        s = strtok(cmdtext, idx);
        if (!s[0]) { SendClientMessage(playerid, 0xFFFFFFFF, "Использование: /time [час 0-23]"); return 1; }
        new h = strval(s);
        if (h < 0 || h > 23) { SendClientMessage(playerid, 0xFF0000FF, "Час: 0-23"); return 1; }
        SetWorldTime(h);
        AdminMsg(playerid, "[Atagi] Время установлено.");
        return 1;
    }
    if (strcmp(cmd, "/weather", true) == 0)
    {
        new s[128];
        s = strtok(cmdtext, idx);
        if (!s[0]) { SendClientMessage(playerid, 0xFFFFFFFF, "Использование: /weather [id 0-45]"); return 1; }
        new w = strval(s);
        if (w < 0 || w > 45) { SendClientMessage(playerid, 0xFF0000FF, "Погода: 0-45"); return 1; }
        SetWeather(w);
        AdminMsg(playerid, "[Atagi] Погода установлена.");
        return 1;
    }

    // ---------- /announce ----------
    if (strcmp(cmd, "/announce", true) == 0)
    {
        new text[128];
        strrest(cmdtext, idx, text, sizeof(text));
        if (!text[0]) { SendClientMessage(playerid, 0xFFFFFFFF, "Использование: /announce [текст]"); return 1; }
        new msg[144];
        format(msg, sizeof(msg), "[Atagi] %s", text);
        SendClientMessageToAll(0xFFAA00FF, msg);
        return 1;
    }

    // ---------- /kick /ban ----------
    if (strcmp(cmd, "/kick", true) == 0)
    {
        new s[128];
        s = strtok(cmdtext, idx);
        if (!s[0]) { SendClientMessage(playerid, 0xFFFFFFFF, "Использование: /kick [id]"); return 1; }
        new target = strval(s);
        if (!IsPlayerConnected(target)) { SendClientMessage(playerid, 0xFF0000FF, "Игрок не найден"); return 1; }
        Kick(target);
        return 1;
    }
    if (strcmp(cmd, "/ban", true) == 0)
    {
        new s[128];
        s = strtok(cmdtext, idx);
        if (!s[0]) { SendClientMessage(playerid, 0xFFFFFFFF, "Использование: /ban [id]"); return 1; }
        new target = strval(s);
        if (!IsPlayerConnected(target)) { SendClientMessage(playerid, 0xFF0000FF, "Игрок не найден"); return 1; }
        Ban(target);
        return 1;
    }

    return 0;
}
