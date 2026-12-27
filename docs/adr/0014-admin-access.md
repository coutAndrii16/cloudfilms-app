# ADR-0014: Доступ в адмінку — окремий хост, allow-list і Entra ID

Status: Accepted (Андрій, 26.12)
Date: 2026-12-06
Deciders: Андрій, Павло

## Context

Адміністратор входить через Microsoft Entra ID (ADR-0005). Питання: як
захистити вхід в адмінку на рівні мережі, як це написати кодом, і чи треба
приховувати адмінку у фронтенді. Адмін-операції (каталог, сеанси, перевірка
квитків) міняють дані, від яких залежать гроші. Якщо адмін-API живе на тому
самому хості, що публічний, фільтрувати його мережею за шляхом неможливо, а
будь-яка вада публічної поверхні торкається й адміна. Приховування у
фронтенді — не захист: будь-хто може викликати API напряму.

## Options

1. **Той самий хост, посилання сховане в UI.** Security by obscurity; годиться
   лише як зручність, не як захист.
2. **Той самий хост, лише автентифікація в застосунку.** Достатньо
   функційно; але адмін-поверхня доступна з будь-якої адреси.
3. **Окремий хост `admin.<domain>` + allow-list адрес у nginx + Entra ID із
   роллю в застосунку.**
4. **WAF (Application Gateway / Front Door) + приватний ендпоінт або VPN.**
   Найсильніше; коштує грошей — як наступний крок.
5. **Entra ID Conditional Access** (обмеження адмін-застосунку за
   місцем/мережею). Доповнює варіанти 2–3; потребує ліцензії Entra ID P1.

## Decision

Обрано варіант 3; 4 і 5 — як підсилення згодом. Шари:

| Шар | Що | Де реалізовано |
|---|---|---|
| Мережа | `admin.<domain>` → окремий server-блок nginx: дозволені адреси, решті `deny` | Ansible, `roles/nginx/templates/admin-site.conf.j2`; список адрес — змінна `admin_allowed_cidrs` в інвентарі |
| Ідентичність | Entra ID, authorization code + PKCE, лише свій tenant | Api, `Microsoft.Identity.Web` |
| Авторизація | політика `Admin` для `/admin/graphql` і `/api/admin/*` — на кожен запит, не лише на вхід | Api |
| Схема | адмін-поля лише в `/admin/graphql`; у публічній схемі їх немає | Api (ADR-0007) |
| Аудит | дії адміна → таблиця `audit.AdminActions` | Api |
| UI | посилання на адмінку в публічному SPA відсутнє — зручність, не захист | фронтенд |

Ескіз nginx (рендерить Ansible):

```nginx
server {
    listen 443 ssl;
    server_name {{ admin_hostname }};

    {% for cidr in admin_allowed_cidrs %}
    allow {{ cidr }};
    {% endfor %}
    deny  all;

    location /              { proxy_pass http://frontend; }
    location /admin/graphql { proxy_pass http://api:8080; }
}
```

Ескіз ASP.NET Core (сигнатури — за документацією Microsoft.Identity.Web):

```csharp
builder.Services.AddAuthentication(o => { o.DefaultScheme = "Smart"; o.DefaultChallengeScheme = "Smart"; })
    .AddPolicyScheme("Smart", "User or admin", o =>
        o.ForwardDefaultSelector = ctx => IsAdminPath(ctx.Request.Path) ? "Admin" : "User")
    .AddCookie("User")
    .AddMicrosoftIdentityWebApp("Admin", builder.Configuration.GetSection("Entra"));

builder.Services.AddAuthorization(o => o.AddPolicy("Admin", p => p
    .RequireAuthenticatedUser()
    .AddAuthenticationSchemes("Admin")
    .RequireRole("CinemaAdmin")));   // app role в реєстрації застосунку
```

## Consequences

\+ захист у глибину: помилка в одному шарі не відкриває адмінку;
\+ адмін-схема недосяжна з публічного хоста;
\+ на захисті легко пояснити, чому приховування у фронтенді не вважається захистом.
− адміни прив'язані до дозволених адрес: вхід з мобільного або з іншої мережі —
  правка allow-list (чи VPN — окремо);
− другий hostname: запис DNS, сертифікат (SAN або wildcard), окремий redirect
  URI в реєстрації Entra;
− якщо адреси адмінів динамічні, allow-list стає тягарем — тоді переходимо
  до варіанту 4 або 5.
