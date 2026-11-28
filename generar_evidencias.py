"""Ejecuta las pruebas por el gateway y genera una imagen PNG por prueba.
Uso: python evid.py local|nube|local502  <carpeta_salida>
"""
import json, sys, os, time, html, subprocess, datetime, tempfile
import requests
from PIL import Image, ImageChops

MODE, OUT = sys.argv[1], sys.argv[2]
EDGE = r"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe"
GW = {"local": "http://localhost:5100", "local502": "http://localhost:5100",
      "nube502": "https://vet-lab15-gateway.onrender.com", "nube": "https://vet-lab15-gateway.onrender.com"}[MODE]
MS2 = {"local": "http://localhost:5200", "local502": "http://localhost:5200",
       "nube502": "https://vet-lab15-vacunas.onrender.com", "nube": "https://vet-lab15-vacunas.onrender.com"}[MODE]
PREFIX = "L" if MODE.startswith("local") else "N"
ENTORNO = "LOCAL (mi equipo)" if PREFIX == "L" else "NUBE (Render + Supabase)"
VET = {"correo": "veterinario@veterinaria.com", "clave": "Vet#2026!Clave"}
RECEP = {"correo": "recepcion@veterinaria.com", "clave": "Recep#2026!Clave"}
STATE = os.path.join(OUT, f".state_{PREFIX}.json")


def short_tok(t):
    return t[:28] + "…" + t[-10:] if t and len(t) > 50 else t


def call(method, url, token=None, body=None, timeout=120):
    h = {"Accept": "application/json"}
    if body is not None:
        h["Content-Type"] = "application/json"
    if token:
        h["Authorization"] = "Bearer " + token
    t0 = time.time()
    r = requests.request(method, url, headers=h, json=body, timeout=timeout)
    ms = int((time.time() - t0) * 1000)
    return r, h, ms


def pretty(text):
    if not text:
        return "(sin cuerpo)"
    try:
        o = json.loads(text)
        if isinstance(o, dict) and "token" in o:
            o["token"] = short_tok(o["token"])
        s = json.dumps(o, indent=2, ensure_ascii=False)
    except Exception:
        s = text
    lines = s.splitlines()
    if len(lines) > 34:
        lines = lines[:34] + [f"… ({len(s.splitlines()) - 34} líneas más)"]
    return "\n".join(l if len(l) <= 110 else l[:110] + "…" for l in lines)


COLORS = {2: "#16a34a", 4: "#ea580c", 5: "#dc2626"}


def render(fname, title, nota, method, url, req_h, body, r, ms):
    code = r.status_code
    color = COLORS.get(code // 100, "#475569")
    shown_h = {k: (("Bearer " + short_tok(v[7:])) if k == "Authorization" else v) for k, v in req_h.items()}
    keep = ["Content-Type", "Date", "Server", "Location", "WWW-Authenticate", "Content-Length"]
    resp_h = {k: v for k, v in r.headers.items() if k in keep}
    now = datetime.datetime.now().strftime("%d/%m/%Y %H:%M:%S")
    hrows = lambda d: "".join(f"<tr><td class=k>{html.escape(k)}</td><td>{html.escape(str(v))}</td></tr>" for k, v in d.items()) or "<tr><td>(ninguno)</td></tr>"
    page = f"""<!doctype html><html><head><meta charset=utf-8><style>
body{{margin:0;background:#ffffff;font-family:Segoe UI,Arial,sans-serif}}
.card{{margin:18px;border:1px solid #cbd5e1;border-radius:10px;overflow:hidden;width:1180px;background:#fff}}
.top{{background:#0f172a;color:#fff;padding:12px 18px;display:flex;justify-content:space-between;align-items:center}}
.top h1{{font-size:19px;margin:0}} .env{{font-size:13px;background:#334155;padding:4px 10px;border-radius:12px}}
.url{{display:flex;gap:10px;align-items:center;padding:12px 18px;border-bottom:1px solid #e2e8f0;background:#f8fafc}}
.m{{font-weight:700;color:#fff;background:#2563eb;padding:4px 10px;border-radius:5px;font-size:14px}}
.u{{font-family:Consolas,monospace;font-size:15px}}
.cols{{display:flex}} .col{{flex:1;padding:12px 18px;min-width:0}} .col+.col{{border-left:1px solid #e2e8f0}}
h2{{font-size:13px;text-transform:uppercase;color:#64748b;margin:4px 0 8px}}
table{{font-family:Consolas,monospace;font-size:12.5px;border-collapse:collapse;margin-bottom:10px}}
td{{padding:2px 8px 2px 0;vertical-align:top;word-break:break-all}} .k{{color:#7c3aed;white-space:nowrap}}
pre{{font-family:Consolas,monospace;font-size:12.5px;background:#f1f5f9;border-radius:6px;padding:10px;margin:0;white-space:pre-wrap;word-break:break-all}}
.st{{display:flex;gap:14px;align-items:center;margin-bottom:10px}}
.badge{{background:{color};color:#fff;font-weight:700;font-size:20px;padding:6px 14px;border-radius:6px}}
.meta{{color:#475569;font-size:13px}}
.nota{{padding:10px 18px;background:#fefce8;border-top:1px solid #fde68a;font-size:14px;color:#713f12}}
</style></head><body><div class=card>
<div class=top><h1>{html.escape(title)}</h1><span class=env>{ENTORNO} · {now}</span></div>
<div class=url><span class=m>{method}</span><span class=u>{html.escape(url)}</span></div>
<div class=cols><div class=col><h2>Petición</h2><table>{hrows(shown_h)}</table>
<h2>Body</h2><pre>{html.escape(pretty(json.dumps(body)) if body is not None else "(sin cuerpo)")}</pre></div>
<div class=col><h2>Respuesta</h2><div class=st><span class=badge>{code} {html.escape(r.reason or "")}</span><span class=meta>{ms} ms</span></div>
<table>{hrows(resp_h)}</table><h2>Body</h2><pre>{html.escape(pretty(r.text))}</pre></div></div>
<div class=nota>{html.escape(nota)}</div></div></body></html>"""
    tmp = os.path.join(tempfile.gettempdir(), "evid_card.html")
    with open(tmp, "w", encoding="utf-8") as f:
        f.write(page)
    png = os.path.join(OUT, fname + ".png")
    subprocess.run([EDGE, "--headless=new", "--disable-gpu", "--hide-scrollbars",
                    "--force-device-scale-factor=1.5", f"--screenshot={png}",
                    "--window-size=1220,1500", "file:///" + tmp.replace("\\", "/")],
                   check=True, capture_output=True)
    im = Image.open(png).convert("RGB")
    bg = Image.new("RGB", im.size, (255, 255, 255))
    box = ImageChops.difference(im, bg).getbbox()
    if box:
        pad = 20
        im = im.crop((max(box[0] - pad, 0), max(box[1] - pad, 0), min(box[2] + pad, im.width), min(box[3] + pad, im.height)))
    im.save(png)
    print(f"{fname}: {code} ({ms} ms)")
    return r


def step(fname, title, nota, method, path, token=None, body=None, base=None):
    url = (base or GW) + path
    r, h, ms = call(method, url, token, body)
    return render(fname, title, nota, method, url, h, body, r, ms)


if MODE == "local502":
    st = json.load(open(STATE))
    step(f"{PREFIX}12_502_vacunas_ms2_detenido", "502 · Gateway sin respuesta del microservicio 2",
         "VacunasApi (puerto 5200) está detenido. El gateway no puede conectarse al downstream y responde 502 Bad Gateway.",
         "GET", "/gateway/vacunas", st["vet"])
    sys.exit()
if MODE == "nube502":
    st = json.load(open(STATE))
    r = step("N12_caida_vacunas_ms2_suspendido", "Caída del microservicio 2 en la nube (VacunasApi suspendido)",
         "VacunasApi está suspendido en Render. El gateway no obtiene respuesta válida del downstream y devuelve este error; la API S14 sigue funcionando.",
         "GET", "/gateway/vacunas", st["vet"])
    sys.exit()

os.makedirs(OUT, exist_ok=True)
if PREFIX == "N":  # despertar servicios gratuitos de Render
    for u in (GW + "/gateway/mascotas/especies", MS2 + "/api/vacunas", "https://vet-lab15-api.onrender.com/api/mascotas/especies"):
        try: requests.get(u, timeout=120)
        except Exception as e: print("wake", u, e)

r = step(f"{PREFIX}01_200_login_veterinario", "200 · Login Veterinario por el gateway",
         "POST /gateway/auth/login se reenvía a la API S14 (/api/auth/login). Devuelve el JWT del rol Veterinario.",
         "POST", "/gateway/auth/login", body=VET)
vet = r.json()["token"]
r = step(f"{PREFIX}02_200_login_recepcionista", "200 · Login Recepcionista por el gateway",
         "Mismo endpoint; devuelve el JWT del rol Recepcionista.", "POST", "/gateway/auth/login", body=RECEP)
recep = r.json()["token"]
step(f"{PREFIX}03_200_get_vacunas_ms2", "200 · GET vacunas (microservicio 2) con token",
     "/gateway/vacunas se reenvía a VacunasApi (/api/vacunas). El gateway valida el token y el MS2 responde la lista.",
     "GET", "/gateway/vacunas", vet)
step(f"{PREFIX}04_200_get_mascotas_ms1", "200 · GET mascotas (microservicio 1) con token",
     "/gateway/mascotas se reenvía a la API S14 (/api/mascotas).", "GET", "/gateway/mascotas", recep)
r = step(f"{PREFIX}05_201_post_mascota_recepcionista", "201 · POST mascota con rol Recepcionista",
         "Ruta de escritura protegida en el gateway; la API crea la mascota y responde 201 Created.",
         "POST", "/gateway/mascotas", recep,
         {"nombre": "Toby Lab15", "especie": "Perro", "raza": "Beagle", "fechaNacimiento": "2022-02-20", "peso": 12.5, "propietarioId": 2})
new_id = r.json().get("id")
step(f"{PREFIX}06_204_put_mascota", f"204 · PUT mascota {new_id}",
     "Actualiza la mascota recién creada. La API responde 204 No Content.",
     "PUT", f"/gateway/mascotas/{new_id}", recep,
     {"nombre": "Toby Editado", "especie": "Perro", "raza": "Beagle", "fechaNacimiento": "2022-02-20", "peso": 13.2, "propietarioId": 2})
step(f"{PREFIX}07_403_delete_recepcionista", f"403 · DELETE mascota {new_id} con rol Recepcionista",
     "El token es válido (pasa el gateway) pero la API solo permite eliminar al rol Veterinario → 403 Forbidden.",
     "DELETE", f"/gateway/mascotas/{new_id}", recep)
step(f"{PREFIX}08_204_delete_veterinario", f"204 · DELETE mascota {new_id} con rol Veterinario",
     "El Veterinario sí puede eliminar. La API responde 204 No Content.",
     "DELETE", f"/gateway/mascotas/{new_id}", vet)
step(f"{PREFIX}09_401_post_sin_token_gateway", "401 · POST mascota sin token",
     "La ruta de escritura tiene AuthenticationOptions en Ocelot: el gateway rechaza la petición sin llegar a la API.",
     "POST", "/gateway/mascotas", None,
     {"nombre": "Sin Token", "especie": "Gato", "raza": "Mestizo", "fechaNacimiento": "2022-02-20", "peso": 4, "propietarioId": 2})
step(f"{PREFIX}10_401_vacunas_sin_token_gateway", "401 · GET vacunas sin token",
     "La ruta /gateway/vacunas exige Bearer en el gateway → 401 Unauthorized.", "GET", "/gateway/vacunas")
step(f"{PREFIX}11_404_get_mascota_inexistente", "404 · GET mascota 999 (no existe)",
     "El gateway reenvía y la API responde 404 Not Found porque el id no existe.", "GET", "/gateway/mascotas/999", vet)
step(f"{PREFIX}13_401_directo_ms2_sin_token", "401 · Llamada directa al microservicio 2 sin token",
     "Saltando el gateway, VacunasApi también valida el JWT por su cuenta → 401.", "GET", "/api/vacunas", base=MS2)
json.dump({"vet": vet, "recep": recep}, open(STATE, "w"))
