#!/usr/bin/env python3
"""Précharger le modèle choisi dans Ollama local sans transmettre de données de partie."""
import json
import pathlib
import sys
import time
import urllib.request

DOSSIER = pathlib.Path(__file__).resolve().parent
URL = "http://127.0.0.1:11434"
try:
    lignes = (DOSSIER / "modele.txt").read_text(encoding="utf-8").splitlines()
    modele = next((x.strip() for x in lignes if x.strip() and not x.strip().startswith("#")), None)
    with urllib.request.urlopen(URL + "/api/tags", timeout=5) as rep:
        installes = [m.get("name") for m in json.load(rep).get("models", []) if m.get("name")]
    if modele is None:
        modele = installes[0] if installes else None
    if modele not in installes:
        raise ValueError("Modèle absent d'Ollama : " + (modele or "aucun modèle disponible"))
    print("Chargement de", modele, "dans Ollama local ; patientez…", flush=True)
    debut = time.monotonic()
    corps = json.dumps({"model": modele, "prompt": "", "stream": False, "keep_alive": "30m"}).encode("utf-8")
    req = urllib.request.Request(URL + "/api/generate", data=corps, headers={"Content-Type": "application/json"})
    with urllib.request.urlopen(req, timeout=180) as rep:
        resultat = json.load(rep)
    if not resultat.get("done"):
        raise ValueError("Ollama n'a pas confirmé le chargement")
    print("Modèle chargé en", round(time.monotonic() - debut, 1), "secondes. Durée de maintien demandée : 30 minutes.")
    print("Le serveur peut néanmoins le décharger ; aucune garantie de vitesse pendant le jeu.")
except Exception as e:
    print("Préchargement impossible :", e, file=sys.stderr)
    sys.exit(1)
