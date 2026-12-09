#!/usr/bin/env python3
"""Serveur Ollama simulé : passer la commande exécutant VenusMemoireIATests."""
import http.server, json, subprocess, sys, threading
if len(sys.argv) < 2:
    raise SystemExit("Fournir la commande du test compilé.")
records = []
class Handler(http.server.BaseHTTPRequestHandler):
    def log_message(self, *args): pass
    def answer(self, value):
        data = json.dumps(value).encode(); self.send_response(200); self.send_header('Content-Length', str(len(data))); self.end_headers(); self.wfile.write(data)
    def do_GET(self): self.answer({'models': [{'name': 'modele-test'}]})
    def do_POST(self):
        req = json.loads(self.rfile.read(int(self.headers['Content-Length']))); records.append(req)
        if req['system'].startswith('Classe le ton'): response = 'NEUTRE'
        elif len(records) == 1: response = 'Regardons les statistiques du jeu.'
        else: response = "Je ne sais pas si j'ai une blessure."
        self.answer({'response': response})
server = http.server.HTTPServer(('127.0.0.1', 11434), Handler)
thread = threading.Thread(target=server.serve_forever, daemon=True); thread.start()
try: subprocess.run(sys.argv[1:], check=True)
finally: server.shutdown(); server.server_close(); thread.join()
if len(records) != 3: raise SystemExit('Nombre de tentatives ou de classifications incorrect')
a, b = records[:2]
for req in (a, b):
    if not all(x in req['prompt'] for x in ['QUESTION PRECEDENTE', 'REPONSE PRECEDENTE', 'Tu as mal ?', 'FIN DES FAITS']): raise SystemExit('Contexte requis absent')
    if 'AUTRE SCENE PRIVEE' in req['prompt']: raise SystemExit('Fuite entre affaires')
    if req.get('think') is not False or req.get('options', {}).get('num_predict') != 120: raise SystemExit('Réglages rapides absents')
if 'précédente réponse était invalide' not in b['prompt']: raise SystemExit('Reprise non signalée')
print('API simulée : mémoire isolée, rejet, reprise et classification séparée vérifiés.')
