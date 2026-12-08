# .NET 8 Reflection Client Codegen (Flutter + Laravel)

Obviously, when you maintain a `live .NET 8 API` with dozens to hundred of endpoints serving both *iOS/Android* (`Flutter`) and a *web admin* (`Laravel`) times multiple different projects, keeping Rest-API like Postman, Dart models, and PHP/TS contracts synced by hand is boring and error-prone. One renamed field or missing nullable could easily breaks prod without anyone noticed once the project grows big enough (like ours). So I ditched Swagger completely and built a lightweight **C# reflection generator** right inside the API --plus a runtime filter that screams loud if any endpoint lies about its return type.

> This is no more than an architecture reference snapshot (don't expect a runnable or maintained template). I will just focus on design decisions and flow patterns. I stripped all identifiers on purpose.

---

## Context & Constraints

- **Multi-client reality**: The `.NET 8` backend serves both `Flutter` (mobile) and `Laravel` (web admin) across `~25,000 active users`. And we have many API accross projects to grow and maintain.
- **Team size**: from the entire department, only 2 peoples asigned to this task. `Me` covering BE (DB - API - third party integrations) and critical FE features and wiring (codegen - time tamper - notification - mvp research - splash checks like session and version - and so on), while I leave UI finalization, FE-test, deployment, documentation/policies to the `FE person`. I won't talk about my FE contributions here, focus more on the BE architectural decisions. Quick overview, ~75% of my team know SQL-Server and C# (Mainly VB), so `Procedure Centric` pattern is required in every API I made, so more of us could reach and maintain the product when needed.
- **What broke before**:
  - **Multi-version mobile apps**: Unlike web, you can't force all mobile users to update on day 1. Any change in a live `API signature` (input or DTO fields) breaks older app builds still out in the wild. Let alone how long it could take to wait the PlayStore AppStore review for even just a tiny critical hotfix. Not to mention, by UX rule, you should not force user too often to update --except it is critical--, because it will drop user retentions which could result into income losses (the whole reason why we allow range of versions for mobile app).
  - **Contract drift**: Updating a `DTO` or `API-input` in C# meant manually updating Postman/Swagger, then telling FE to update Dart models, then telling web to update PHP/TS shapes. You can see right, this is very human-dependent and easy to get some minor mistakes that turned out to be fatal. Tests never 100% guarantee to notice the silent-failures. And when it goes shipped live to users, it could affect the company's branding and integrity. For example, a bug in setting like fontsize or article feature could be minor, compared to a silent bug in authentication flow like login register or resetpass. or just be in the OTP or purchase, which causes direct cost increase to the company.
  - **Maintenance and development schedule**: Manually checking these `API signature`s changes adds mental weight to anyone work on it, corrupt people's brain-context and focus, and adding extra hours to days in the tight schedule that could translate into delay and loss to some potential traffics and time-related momentums, which indirectly translates into company revenue. With no real benefit, instead, it is just even more error prone than any automated approach.
- **Goal**: Make the `.NET 8` assembly the **single source of truth**. It should be able to fully generate the entire `Dart` and `Laravel/TypeScript` fields at once, with deprecation or new field notes. This will be all win, because it is a 100% mirror of what actually runs in API and will `never drift`. Mainly, foreach connected product to the API, I need to generate the `api_inputs` for call parameters, `api_responses` for DTOs, and `api_calls` for the how I call each endpoint and what headers apply. they are interlinked, and possibly the models are reused accross the frontend codebase for caching and state managements.

---

## Architecture & Flow

```mermaid
flowchart LR
    DEV["Dev / FE Engineer (with dev token)"] --> EP_F["GET /dev/gen/flutter/*"]
    DEV --> EP_L["GET /dev/gen/laravel/*"]

    subgraph API[".NET 8 Assembly (Single Source of Truth)"]
        EP_F --> REF_F
        CTRL["Controllers + DTOs + Attributes"] --> REF_F["Flutter Reflection Engine (Isolated)"]
        CTRL --> REF_L["Laravel Reflection Engine (Isolated Twin)"]
        EP_L --> REF_L
    end

    REF_F --> DART_I["api_inputs.dart"]
    REF_F --> DART_R["api_responses.dart"]
    REF_F --> DART_C["api_calls.dart"]
    REF_L --> PHP_I["api_inputs.ts"]
    REF_L --> PHP_R["api_responses.ts"]
    REF_L --> PHP_C["api_calls.php"]
```

---

## Key Patterns

### 1. Attribute-Based Generators (`[Generator_flutter]`, `[Generator_laravel]`)

I created custom attributes in my APIs. then, I just use them accross controllers. Every controller can get none, one of generator attribute, or all generator attributes at once, it's all free up to project requirements.

```csharp
[Generator_flutter] // when we need Flutter to call endpoints declared here
[Generator_laravel] // if we need Laravel to call endpoints declared here
[ApiController]
[Route(AppRoute.Product.Controller)]
public sealed class ProductController : ControllerBase
{
    // ... the endpoints 
}
```

Then, in the `dev/gen/*` endpoints, I just detect all controllers that have related attribute, and generate the 3 pairs of `api_calls` `api_inputs` `api_responses`. Because all of this are done in runtime, means, whatever it generates will exactly mirror what is live in the API.

```csharp
[DevTools] // attribute to detect dev endpoints, when later needed. like, to do middlewares
[ApiController]
[Route("dev/gen/flutter")]
public sealed class FlutterGenController : ControllerBase
{
    [HttpGet("api-calls")]
    public ActionResult api_calls() => Flutter_calls.GetAll();       // returns api_calls.dart

    [HttpGet("api-inputs")]
    public ActionResult api_inputs() => Flutter_inputs.GetAll();         // returns api_inputs.dart

    [HttpGet("api-responses")]
    public ActionResult api_responses() => Flutter_responses.GetAll();   // returns api_responses.dart
}
```

Here how it looks like, the generated result. each file meant to be free from human intervention, just paste it in the Flutter side, and any changes will notice `Dart linter` so runtime errors will notice the FE team directly.

**`api_calls.dart`** *(imports + generated methods + `_call` / `_callFile` / `_callBytes` helpers)*:
```dart
// ignore_for_file: unused_element, file_names, constant_identifier_names, non_constant_identifier_names, camel_case_types
import 'dart:io';
import 'dart:convert';
import 'dart:typed_data';
import 'package:dio/dio.dart';
import 'dio_http.dart';
import 'api_responses.dart';
import 'api_inputs.dart';

class API_calls {
  API_calls._(); // force static access, prevent () access

  /// type `GET` call, needs Authorization header
  static Future<voucher_claimable_DTO> app_voucher_claimable({required voucher_claimable_fromQuery input}) async =>
      voucher_claimable_DTO.fromJson(
        (await _call('/app/voucher/claimable', 'GET', true, {...input.toJson()})).data ?? {},
      );

  /// type `POST` call, needs Authorization header
  static Future<voucher_claim_DTO> app_voucher_claim({required voucher_claim_fromBody input}) async =>
      voucher_claim_DTO.fromJson((await _call('/app/voucher/claim', 'POST', true, {...input.toJson()})).data ?? {});

  // ... other generated endpoints

  static Future<Response> _call(String path, String method, bool isNeedAuth, Map<String, dynamic>? data) async {
    switch ((method, isNeedAuth)) {
      case ('POST', true):  return await DioHttp.authorizedJson.post(path, data: data);
      case ('POST', false): return await DioHttp.json.post(path, data: data);
      case ('GET', true):   return await DioHttp.authorized.get(path, queryParameters: data);
      case ('GET', false):  return await DioHttp.json.get(path, queryParameters: data);
      default:              throw UnsupportedError('Unsupported method or auth combination');
    }
  }

  static Future<Response> _callFile(String path, File file, [Map<String, dynamic>? extra]) async {
    var data = FormData.fromMap({'file': await MultipartFile.fromFile(file.path), ...?extra});
    return await DioHttp.authorizedFile.post(path, data: data);
  }
  // + _callBytes(...) for binary/PDF/Excel downloads
}
```

**`api_inputs.dart`** *(mirrors every `[FromQuery]` and `[FromBody]` input class)*:
```dart
// ignore_for_file: file_names, constant_identifier_names, non_constant_identifier_names, camel_case_types

// GET app/voucher/claimable -> FromQuery voucher_claimable_fromQuery
class voucher_claimable_fromQuery {
  const voucher_claimable_fromQuery({this.page_number, this.page_size, this.search});

  final int? page_number;
  final int? page_size;
  final String? search;

  Map<String, dynamic> toJson() => {'page_number': page_number, 'page_size': page_size, 'search': search};
}

// POST app/voucher/claim -> FromBody voucher_claim_fromBody
class voucher_claim_fromBody {
  const voucher_claim_fromBody({required this.voucher_id_or_code});

  final String voucher_id_or_code;

  Map<String, dynamic> toJson() => {'voucher_id_or_code': voucher_id_or_code};
}
```

**`api_responses.dart`** *(mirrors every response DTO + nested objects, `fromJson`, optional `toJson` & `copyWith`)*:
```dart
// ignore_for_file: file_names, constant_identifier_names, non_constant_identifier_names, camel_case_types

// endpoint: version -> Version_DTO
class Extra_data_DTO {
  const Extra_data_DTO({this.is_allow_google_oauth, this.is_hide_old_camera});

  final bool? is_allow_google_oauth;
  final bool? is_hide_old_camera;

  factory Extra_data_DTO.fromJson(Map<String, dynamic> json) => Extra_data_DTO(
    is_allow_google_oauth: json['is_allow_google_oauth'] as bool?,
    is_hide_old_camera: json['is_hide_old_camera'] as bool?,
  );

  Map<String, dynamic> toJson() => {
    'is_allow_google_oauth': is_allow_google_oauth,
    'is_hide_old_camera': is_hide_old_camera,
  };
}

class Version_DTO {
  const Version_DTO({this.isSuccess, this.message, this.is_need_update, this.extra_datas});

  final bool? isSuccess;
  final String? message;
  final bool? is_need_update;
  final Extra_data_DTO? extra_datas;

  factory Version_DTO.fromJson(Map<String, dynamic> json) => Version_DTO(
    isSuccess: json['isSuccess'] as bool?,
    message: json['message'] as String?,
    is_need_update: json['is_need_update'] as bool?,
    extra_datas: json['extra_datas'] == null
        ? null
        : Extra_data_DTO.fromJson(json['extra_datas'] as Map<String, dynamic>),
  );
  // + toJson() & copyWith() when decorated with [Generate_toJson] / [Generate_copyWith]
}
```

### 2. Fail-Loud Reflection + Runtime Contract Guard

A generator is useless if an endpoint quietly breaks the contract, like, let's say the route is not registered, or the return is not consistent and not matching what is declared in the method (C# compiles `Ok(object)` with zero warning even when `ActionResult<T>` promises a specific DTO):

```csharp
[HttpGet("detail")]
public async Task<ActionResult<product_detail_DTO>> detail([FromQuery] product_detail_fromQuery input, CancellationToken ct)
{
    // Compiles fine in C# -- but silently breaks the generated Dart/TS client
    if (string.IsNullOrEmpty(input.product_nickname))
        return Ok(new { toast = "product nickname is now required", another_field = "random data" });

    return Ok(product_detail_DTO.from_model(await product_query.detail(input, ct)));
}
```

So I enforce rules at **two** stages, using middleware:

- **Generation time**: If even *one* method is missing an `[Http*]` attribute, isn't registered in `AppRoute`, or omits `Task<ActionResult<MyDto>>`, the generator refuses to output partial files and throws a loud `500` naming the exact offending endpoint with some generic guide to fix.
- **Runtime (`ForceEndpointReturnTypeDeclaration`)**: A global `IAsyncActionFilter` checks every 2xx response against the controller's declared `ActionResult<T>`. If a dev accidentally returns `Ok(WrongDto)` instead of `Ok(DeclaredDto)`, it crashes loud with an exact fix message:

```csharp
if (!declared.IsAssignableFrom(actualType))
{
    executed.Result = new Err500(
        $"// signature is [{declared.Name}] while result is [{actualType.Name}]");
}
```

so, any `inconsistent-return` in the controller will cause the deployment to fail, means any deployed API are guaranteed to have the `consistent-return` pattern, which guarantees the generator correctness.

### 3. Attribute-Based Generation Types (`[Generate_toJson]`, `[Generate_fromJson]`, `[Generate_copyWith]`, etc)

Some models you need extra methods, and some you don't. when relying on standard generators out there, usually you get them all at once even you never really use them nor need them. you could also add custom methods when really needed too -- for example, Firebase FCM `data` payloads flatten every value into `Map<String, String>`, so regular `fromJson` crashes on `int`/`bool`/`DateTime`:

```csharp
[Generate_fromFirebase] // only opt-in on DTOs that actually receive FCM push payloads
public sealed record inbox_notif_DTO
{
    public required string title { get; init; }
    public required int unread_count { get; init; }
    public required bool is_urgent { get; init; }
    public required DateTime sent_at { get; init; }
}
```

Generated Dart output:

```dart
factory inbox_notif_DTO.fromFirebase(Map<String, String> data) => inbox_notif_DTO(
  title: data['title'],
  unread_count: data['unread_count'] == null ? null : int.tryParse(data['unread_count']!),
  is_urgent: data['is_urgent'] == null ? null : (data['is_urgent'] == 'true'),
  sent_at: data['sent_at'] == null ? null : DateTime.tryParse(data['sent_at']!),
);
```

### 4. Attribute-Based Versioning (`[New]` & `[Deprecated]`)

Because older mobile builds stay live in production, you never change API signatures (way to call, input parameters, and DTO fields) directly. Instead, you add a new field and tag lifecycle with attributes that translates straight into generated Dart/TS deprecation comments:

```csharp
[New("android 1.0.6+13, ios 1.0.6+15")]        // this attribute here has no Dart/TS equivalent. so just as documentation of when this field is actually created. If the mentioned version is not released yet, means CRUD can still apply to this fied freely --FE will just re-pull the generator, and if this field is gone, they got red linter in runtime and will notice it directly.
public string new_field { get; init; }

[Deprecated("android 1.0.4+7, ios 1.0.4+9")]   // emitted as @Deprecated in Dart/TS until old store builds age out
public string old_field { get; init; }
```

Generated Dart output:

```dart
final String? new_field;

// @Deprecated('deprecated since android 1.0.4 +7, ios 1.0.4+9')
// final String? old_field;
```

Yes, I comment the deprecated field, so it screams loud. so, linter could easily see where the runtime errors, and FE team can point the fix directly where needed. But, in case a hotfix or priority release is needed and no time to change to the new signature, the FE team can just uncomment the deprecated fields. build will stay success with some linter warnings then.

And anyway, because the API still have the deprecated field in code, the old app will still function like nothing happened. Backward compatible. When the mentioned version in the deprecation is far passed from the minimum version, only then the BE team could delete it.

```csharp
public string new_field { get; init; }

// killed, because the live app minimum version is already "android 1.2.1+16, ios 1.2.1+22"
[Deprecated("android 1.0.4+7, ios 1.0.4+9")]
public string old_field { get; init; }
```

This way, we could minimize the friction between FE and BE team. BE team could report every updates, or just quick "hey I make some update", or say nothing. FE team still know what changes by just pulling the generated files no matter what.

### 5. Multi-Mode in each endpoint method

Every endpoint method, I allow several prefixes to access it. A `/feature/this-endpoint` could have `/dev/feature/this-endpoint` and `/dummy/feature/this-endpoint`. Then I created extensions to detect the prefixes in each call, and decide the DTO final result based on it:

```csharp
[HttpPost("/feature/this-endpoint")]
public async Task<ActionResult<purchase_preview_DTO>> preview([FromBody] purchase_preview_fromBody input, CancellationToken ct)
{
    if (Request.is_dummy()) return Ok(purchase_preview_DTO.dummy()); // short-circuit on /dummy/...
    (bool is_dev, string language, string session) = (Request.is_dev(), Request.header_language(), Request.header_session());
    if (session.token_invalid()) return Unauthorized();

    // is_dev routes the SQL connection to dev DB (/dev/...) vs prod DB (/...)
    purchase_preview_model model = await purchase_query.preview(is_dev, language, session, input, ct);
    if (model.is_force_logout) return Unauthorized();
    if (!model.is_success) return Ok(Failure_DTO.with_message(model.message));

    return Ok(purchase_preview_DTO.from_model(model));
}
```

What is the benefit here, to detect dummy and dev?

The dummy is done with predefined mock values in `DTO.dummy()` class, so FE team can quickly build the UI using mock data without the need to repeat transaction processes to get there. this scales up, if conditions applied could be more than one, I could just create `Request.is_dummy_1()` `Request.is_dummy_2()` with their relative pairs `DTO.dummy_1()` `DTO.dummy_2()` and so on. This is also useful for demo and documentation purposes.

The dev is done, so we can test the current **real live prod API** when needed. Ofcourse, I can create 2 separate docker/container, one is `purely dev` with `no prod connection allowed`, one is the `live production` with both `prod connection` and `dev connection` (via prefix /dev) allowed. So, we don't assume or blind-guessing. final testing in the exact **live prod container** will guarantee no API drift between the `dev-test` and the `expected prod-result`, while for regular testings, edge cases, brute-force, and other develompent side can still be done in the pure-dev container (might also live in separate server if needed, separate server for db also, to make sure the live traffic never get disrupted by tests). In smaller projects where complexity costs too much, having this pattern means I can just have `one single prod container` and do the dev-test directly using the same container, that won't affect the live prod-DB.

---

## Verification

- when a controller return something opposite of what declared (`inconsistent-return`) the endpoint will fail loudly 500 on hit during test.
- when something is wrong and violates the generator rule, it will fail entirely and showing a message pointing at exact cause and location. this way, a generator doing fine is guaranteed to be 1:1 map to the live API signature.
- after every copy, both Flutter and Laravel linters and runtime does catch all deprecated fields. on uncomment deprecated fields, runtime does compile with linter warnings.
- I tested to change several fields in different endpoint collections without telling any to my FE team in Dev environment, not even telling that I made changes, but then FE team could notice all the changes exactly just by generating all the API signatures. Ofcourse, I won't normally do this and prefer to communicate each changes, but in case I missed something to tell (I'm human after all), this guarantees the change will make it to the FE without any problem.
- calling endpoint with custom prefixes, like `/dev` and `/dummy`, works as intended. The `/dev` does mirror full production flow and logic with connection to dev-DB, while the `/dummy` does direct return all mock values for UI modelling.
- when deprecating old fields, old apps still being able to work as intended. Backward compability is guaranteed.
- playing with attributes does change the generation output

---

## Tradeoffs & Known Limits

- **Deliberate code duplication between Flutter and Laravel generators**: Maintaining two parallel reflection engines (~250 lines each) means adding a new reflection rule takes 2 edits instead of 1. Worth it because coupling them risks a web change silently breaking mobile builds.
- **Copy-paste workflow instead of automated OpenAPI CLI toolchain**: Devs hit the dev endpoint and copy-paste the generated file into Flutter/Laravel. I know industrial standard might use an OpenAPI/Swagger codegen CLI in CI instead. But then, it cost you the yaml setup, and when you need to generate for more than one you will need custom code to do it (compared to my stack-able attributes). OpenAPI CLI has no custom deprecation support (like, to say when and which build it got deprecated), which is a concern in our team flow currently. OpenAPI CLI also means the FE team should do some setups on their end, while mine, it is as simple as hitting the endpoint in the same Postman (it exactly is). Instead of doing these setups in FE, I suggest the FE team to just create a single dart (or shell) script like `sync-api.dart`, so it able to sync/update all your `api_*.dart` files every run. For quick and opinionated integration, mine fits better for the team. You will never get version conflict, since this is your own code.
- **No standard OpenAPI spec for external partners**: Ditching Swagger works great when you own both the API and every client (Flutter + Laravel), at the cost of having no standarized OpenAPI JSON to hand to third-party integrators if you ever expose a public partner API. We do have our postman-like collections, which, currently still manual --I can include in the generator if later really needed, just create `Generator_postman`.
- **Runtime guard vs compile-time gate**: `ForceEndpointReturnTypeDeclaration` is an `IAsyncActionFilter`, so a bad `Ok(wrongDto)` is caught when hit in dev/test rather than failing `dotnet build`. I might move this to a Roslyn analyzer or a pre-deploy CI test gate (running generators + `/dummy` routes) so deployment failure guaranteed when the generator rules are violated.
- **Reflection is done on demand**: Yes, the generation is done on each call. but, calling this endpoint can be done in dev environment if production traffic should really guarded from disruptions. otherwise, this on-demand endpoint won't really be an issue anyway, I'd said it's really negligibe to be a concern.
- **Convention-dependent**: Relies on strict team discipline (`Task<ActionResult<T>>` signatures + centralized `AppRoute`). But anyway, I created two kind of check for this, so whoever violate the rule in future could see it and adapt to it more easily. The generator codes are also arguably really small (because we don't need to cover every generic use case unlike public packages), you could use any frontier model and I'm sure they will grab the concept in one hit (or you could read yourself too anyway).

---

## Repository Layout

- [net8/](net8/) -- Mock pattern and flow of the generator (not maintained, not run-able)
