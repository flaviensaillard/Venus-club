#!/usr/bin/env python3
"""Maquettes explicatives du code UI, pas des captures du moteur Unity."""
from PIL import Image, ImageDraw, ImageFont, ImageOps
from pathlib import Path
import textwrap

BASE = Path(__file__).resolve().parents[2]
OUT = Path(__file__).resolve().parent
F = '/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf'
FB = '/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf'

def font(size=16, bold=False): return ImageFont.truetype(FB if bold else F, size)
WHITE=(247,241,246)

def text(d, xy, val, size=16, bold=False, fill=WHITE, width=None, spacing=4):
    f=font(size,bold)
    if width:
        result=[]
        for par in val.split('\n'):
            line=''
            for word in par.split():
                proposed=(line+' '+word).strip()
                if line and d.textlength(proposed,font=f)>width: result.append(line); line=word
                else: line=proposed
            result.append(line)
        val='\n'.join(result)
    d.multiline_text(xy,val,font=f,fill=fill,spacing=spacing)

def btn(d, x,y,w,h,label,kind='inner',size=16):
    if kind=='active': fill=(238,66,148); edge=(254,153,206)
    elif kind=='pink': fill=(166,13,92); edge=(215,71,142)
    else: fill=(83,75,82); edge=(179,167,177)
    d.rounded_rectangle((x,y,x+w,y+h),radius=3,fill=fill,outline=edge,width=1)
    f=font(size,kind!='inner'); lines=label.split('\n'); total=len(lines)*(size+3)-3
    for i,line in enumerate(lines):
        bb=d.textbbox((0,0),line,font=f); length=bb[2]-bb[0]
        d.text((x+(w-length)/2, y+(h-total)/2+i*(size+3)-2),line,font=f,fill=WHITE)

def base(tab, active=True, status='Réglages du mod chargés.'):
    im=Image.new('RGB',(1568,882),(33,28,35)); d=ImageDraw.Draw(im)
    d.rectangle((340,90,1230,810),fill=(21,5,26))
    bg=Image.open(BASE/'assets-mod'/('creche.jpg' if tab=='Crèche' else 'cabinet-medical.jpg')).convert('RGB')
    bg=ImageOps.fit(bg,(870,700),method=Image.Resampling.LANCZOS)
    im.paste(bg,(350,100)); veil=Image.new('RGBA',(820,630),(20,5,26,184)); im.paste(veil,(375,130),veil)
    d=ImageDraw.Draw(im)
    text(d,(400,140),'Suivi du club — version expérimentale',23,True)
    btn(d,1110,140,60,40,'X','pink',20)
    for x,t in ((400,'Grossesses'),(660,'Lactation'),(920,'Crèche')): btn(d,x,190,230,55,t,'active' if t==tab else 'pink',20)
    text(d,(400,255),status,16,True,width=740)
    if tab=='Grossesses':
        btn(d,400,295,230,45,'Suivi : ACTIVÉ' if active else 'Suivi : DÉSACTIVÉ','pink',18)
        text(d,(645,290),'Probabilités : sans pilule / avec pilule',16,True)
        for x,l in ((645,'−'),(752,'+'),(800,'−'),(907,'+')): btn(d,x,317,34,30,l,'pink',18)
        text(d,(686,320),'20 %',16,True); text(d,(841,320),'0,5 %',16,True); text(d,(950,315),'Sauvegardez après réglage.',16,True)
    return im

def finish(im,name):
    crop=im.crop((340,90,1230,810))
    result=Image.new('RGB',(890,780),(22,17,23)); result.paste(crop,(0,36)); d=ImageDraw.Draw(result)
    text(d,(14,8),'MAQUETTE EXPLICATIVE — ce n’est pas une capture du jeu',16,True,fill=(255,194,219))
    text(d,(14,756),'Exemple fictif • portrait non fourni • rendu Unity / Proton non vérifié',14,fill=(205,190,202))
    result.resize((1335,1170),Image.Resampling.LANCZOS).save(OUT/name,quality=88,optimize=True)

def avatar(d,x,y,w=75,h=100):
    d.rectangle((x,y,x+w,y+h),fill=(65,57,66),outline=(172,159,169))
    text(d,(x+6,y+h//2-22),'Portrait\nabsent',14,width=w-8)

def grossesse(active=True, mode='normal', message=None):
    im=base('Grossesses',active); d=ImageDraw.Draw(im)
    text(d,(400,355),'Personnages confirmés adultes : 1',20,True)
    text(d,(400,385),'Suivi expérimental activé. Sauvegardez après modification.' if active else 'Suivi désactivé. La démo reste disponible.',16)
    text(d,(400,412), ('Grossesses : 0  |  Démos : 1  |  Repos : 0  |  Lactation : 0' if mode=='demo' else 'Grossesses : 0  |  Démos : 0  |  Repos : 0  |  Lactation : 1' if mode == 'postnatal' else 'Grossesses : 0  |  Démos : 0  |  Repos : 0  |  Lactation : 0') if mode in ('initial','postnatal','postnatal-fini','demo') else 'Grossesses : 1  |  Démos : 0  |  Repos : 0  |  Lactation : 0',16)
    before=im.copy()
    y=405 if mode=='interrupt' else 455; avatar(d,400,y); text(d,(488,y),'Personnage exemple',20,True); text(d,(800,y),'Bien-être du mod : 50/100',16)
    text(d,(488,y+32), 'DÉMO grossesse : 10 jours restants' if mode=='demo' else 'Aucun suivi en cours' if mode in ('initial','postnatal-fini') else 'Lactation' if mode=='postnatal' else 'Suivi : 0 jours restants' if mode=='term' else 'Suivi : 4 jours restants',16)
    btn(d,488,y+62,200,35,'Pilule : oui')
    if mode in ('initial','postnatal','postnatal-fini','demo'): btn(d,700,y+62,270,35,'Effacer la démo' if mode=='demo' else 'Démarrer une démo')
    if message or mode not in ('initial','postnatal-fini'):
        btn(d,488,y+105,205,34,'Fermer le message' if message else 'Message de suivi !')
    if message: text(d,(705,y+105),message,16,width=410)
    if mode=='term':
        btn(d,488,y+175,145,34,'Crèche +5'); btn(d,638,y+175,145,34,'Placement −5'); btn(d,788,y+175,115,34,'Annuler')
        btn(d,488,y+214,415,34,'Confirmer : naissance, crèche')
    elif mode=='interrupt':
        text(d,(488,y+253),'Interrompre le suivi ? Aucun coût ni effet sur le bien-être n’est encore appliqué.',16,width=620)
        btn(d,488,y+292,270,34,"Confirmer l’interruption"); btn(d,765,y+292,140,34,'Annuler')
    elif mode not in ('initial','postnatal','postnatal-fini','demo'):
        btn(d,488,y+255,270,34,'Envisager une interruption'); btn(d,765,y+255,205,34,'Discuter')
    before.paste(im.crop((400,455,1150,730)),(400,455))
    return before

def dialogue(energie,temperament,bien,choix):
    im=base('Grossesses'); d=ImageDraw.Draw(im)
    text(d,(400,355),'Discussion expérimentale — Personnage exemple',20,True); avatar(d,400,400,120,160)
    st={'fatigue':'Je me sens fatiguée, parlons au calme. ','moyenne':"J’aimerais prendre le temps d’en parler. ",'forme':'Je me sens plutôt en forme pour en discuter. ','inconnue':"Je ne sais pas encore comment je me sens aujourd’hui. "}[energie]
    st += {'Réservée':"J’hésite un peu à aborder le sujet. ",'Directe':'Je préfère en parler franchement. ','Optimiste':'Essayons de trouver une bonne suite. '}[temperament]
    if bien<30: st+='J’aurais besoin de réconfort. '
    elif bien>=70: st+='Je me sens soutenue. '
    st += "Je préférerais que l’enfant aille à la crèche. " if choix=='crèche' else 'Je préférerais un placement. '
    st += 'Je sais que la décision finale vous revient ; je souhaite être écoutée.'
    text(d,(540,400),st,16,width=600)
    text(d,(540,525),f'Tempérament et préférence fictifs du mod. Bien-être : {bien}/100 ; temps du mod : 1. Pas d’effet sur les stats du jeu.',16,width=600)
    text(d,(400,567),'Soutenir : +5 bien-être (max. 100), 1 unité de temps du mod, 1 fois/jour. Interruption : confirmation séparée, sans autre effet.',16,width=750)
    btn(d,400,625,210,42,'Soutenir (+5)'); btn(d,620,625,240,42,"Envisager l’interruption"); btn(d,870,625,200,42,'Retour sans choisir')
    for x,t in ((400,'Réservée'),(585,'Directe'),(770,'Optimiste')): btn(d,x,675,175,38,('* ' if t==temperament else '')+t)
    text(d,(955,675),'Tempérament du mod',16,width=190)
    return im

def lactation():
    im=base('Lactation'); d=ImageDraw.Draw(im)
    text(d,(400,315),'Lactation — état expérimental',20,True)
    text(d,(400,345),'Traite manuelle par fille : 1 fois par jour. Cocktails vendus automatiquement en soirée si l’économie réelle est activée.',16,width=750)
    btn(d,400,393,250,34,'Économie réelle : DÉSACTIVÉE'); text(d,(665,393),'Bonus au club : fin SEX précise, grossesse réelle ou lactation. Suivi actif requis ; sauvegardez.',16,width=480)
    btn(d,400,431,36,30,'−'); text(d,(445,434),'100 / service',16); btn(d,615,431,36,30,'+')
    y=470; avatar(d,400,y,70,95); text(d,(488,y),'Personnage exemple',20,True)
    text(d,(488,y+30),'Lactation : 4 jours restants.',16); text(d,(488,y+60),'Lait : 2/5  |  Cocktails virtuels : 1',16)
    btn(d,488,y+90,190,34,'Traite manuelle'); btn(d,688,y+90,230,34,'Préparer un cocktail')
    text(d,(488,y+132),'Vente automatique pendant la soirée : 150 par cocktail (économie réelle activée).',16,width=620)
    return im

def creche(mode='accueil',kind=0):
    im=base('Crèche'); d=ImageDraw.Draw(im)
    text(d,(400,315),'Crèche — état expérimental',20,True)
    text(d,(400,345),'Crèche : estimation limitée aux profils affichés. Les événements restent simulés.',16,width=750)
    btn(d,400,393,36,30,'−'); text(d,(445,397),'100 / enfant',16); btn(d,570,393,36,30,'+')
    text(d,(615,393),'Estimation : 200 / jour (aucun débit). Sauvegardez.',16,width=525)
    text(d,(400,427),'Cumul indicatif : garde 400 sur 2 jours observés ; événements 25.',16,width=750)
    btn(d,400,465,260,36,'Frais réels : DÉSACTIVÉS')
    if mode=='confirmation-frais': btn(d,670,465,260,36,'Confirmer les débits réels')
    text(d,(400,507),'Garde réelle, si suivi actif : prélèvement aux jours consécutifs observés. 0 prélevés, 0 non prélevés (pas de rattrapage). Solde insuffisant : aucun débit. Événements simulés.',16,width=750)
    # La liste est défilable ; les images montrent différents points de défilement.
    y=575
    if mode in ('accueil','confirmation-frais'):
        text(d,(400,y),'Personnage exemple',20,True)
        text(d,(400,y+30),'Naissances : 2  |  Crèche : 2  |  Placements : 0  |  Interruptions : 0\nFilles : 1  |  Garçons : 1  |  Grossesses gémellaires : 1\nAmbiance de la crèche (mod) : 54/100',16,width=730)
    elif mode=='evenement':
        msgs=["L’équipe propose un atelier de dessin. Que décidez-vous ?", "Un jouet s’est cassé. Faut-il le réparer ou le remplacer ?", "La crèche propose une séance de lecture et de nouveaux livres.", "L’équipe signale une petite fatigue. Quelle suite souhaitez-vous ?"]
        options=[("Accepter l’atelier (25, ambiance +4)","Reporter l’atelier (0, ambiance −1)"),("Réparer le jouet (35, ambiance +2)","Remplacer le jouet (80, ambiance +4)"),("Acheter des livres (50, ambiance +4)","Lecture sans achat (0, ambiance +1)"),("Repos au calme (0, ambiance +2)","Demander une visite (120, ambiance +3)")]
        btn(d,400,y,205,34,'Décision à prendre !'); text(d,(615,y),msgs[kind]+' Les coûts sont simulés : aucun débit du jeu.',16,width=515)
        btn(d,400,y+68,290,34,options[kind][0],size=14); btn(d,700,y+68,300,34,options[kind][1],size=14)
        btn(d,400,y+108,400,38,'Confirmer : '+options[kind][0].split(' (')[0],size=15); btn(d,810,y+108,125,38,'Annuler')
    elif mode=='transfert':
        text(d,(400,y),'Effectifs : crèche 2  |  placement 0',16)
        btn(d,400,y+38,290,34,'Accueillir un enfant en crèche'); btn(d,700,y+38,300,34,'Placer un enfant hors crèche')
        btn(d,400,y+78,390,34,'Confirmer : un enfant hors crèche'); btn(d,800,y+78,120,34,'Annuler')
    elif mode=='historique':
        text(d,(400,y),'Dernières naissances du mod :',16)
        text(d,(400,y+35),'Jour 12 : 2 enfant(s), 1 fille(s) / 1 garçon(s), choix initial : crèche.\nJour 1 : 1 enfant(s), choix initial : placement.',16,width=720)
        text(d,(400,y+100),'Les naissances anciennes ne sont pas inventées.',16)
    return im

finish(grossesse(False,'initial'),'01-grossesses-desactive.jpg')
finish(grossesse(True),'02-grossesses-suivi.jpg')
finish(grossesse(True,'term'),'03-naissance-choix.jpg')
finish(grossesse(True,'interrupt'),'04-interruption-confirmation.jpg')
finish(lactation(),'05-lactation-cocktails.jpg')
finish(creche(),'06-creche-accueil.jpg')
finish(creche('confirmation-frais'),'07-creche-option-frais.jpg')
finish(creche('transfert'),'08-creche-transfert.jpg')
finish(creche('historique'),'09-creche-historique.jpg')
finish(dialogue('fatigue','Réservée',20,'crèche'),'10-dialogue-reservee.jpg')
finish(dialogue('moyenne','Directe',50,'placement'),'11-dialogue-directe.jpg')
finish(dialogue('forme','Optimiste',75,'crèche'),'12-dialogue-optimiste.jpg')
finish(dialogue('inconnue','Réservée',50,'placement'),'13-dialogue-energie-inconnue.jpg')
for i in range(4): finish(creche('evenement',i),f'{14+i:02d}-bulletin-creche-{i+1}.jpg')
messages=[('18-message-debut.jpg',"J’ai une nouvelle à vous annoncer : je suis enceinte. Je voudrais vous en parler."),('19-message-jour3.jpg',"Troisième jour de suivi : j’aimerais faire un point au bureau et discuter de la suite."),('20-message-jour7.jpg',"Septième jour de suivi : le terme approche, prenons le temps de préparer les choix."),('21-message-terme.jpg',"Le terme est arrivé. Un choix expérimental est disponible dans le suivi ; aucun effet sur le budget."),('22-message-fin-repos.jpg',"La période de récupération du suivi est terminée. La restriction de travail n’est pas encore appliquée dans le jeu."),('23-message-fin-lactation.jpg',"La période de lactation et de repos de fertilité du mod est terminée. Le lait déjà collecté reste en réserve.")]
for name,msg in messages: finish(grossesse(True,'postnatal' if name.startswith('22-') else 'postnatal-fini' if name.startswith('23-') else 'normal',message=msg),name)
finish(grossesse(True,'postnatal',message='Naissance enregistrée dans le mod : 2 enfant(s), crèche. Lactation : cinq jours ; récupération : deux jours. Aucun frais appliqué. Bien-être du mod : +5. Détail : 1 fille(s), 1 garçon(s) (jumeaux).'),'24-message-naissance.jpg')
finish(grossesse(True,'initial',message='Interruption enregistrée dans le mod. Aucun coût ni effet sur le bien-être du jeu n’est encore appliqué. Sauvegardez.'),'25-message-interruption.jpg')
finish(grossesse(False,'demo',message='Démo : suivi commencé. Aucun événement du jeu n’a été déclenché.'),'26-message-demo.jpg')
# Aide de lecture : toutes les briques du dialogue, pas une fenêtre native du jeu.
im=Image.new('RGB',(1335,1170),(31,20,32)); d=ImageDraw.Draw(im)
text(d,(50,35),"DIALOGUES : VARIANTES ACTUELLES",30,True,fill=(255,204,225))
text(d,(50,85),"Récapitulatif des textes combinés par le mod — pas une capture du jeu.",20,width=1220)
sections=[
    ("SELON L’ÉNERGIE", ["Fatiguée : Je me sens fatiguée, parlons au calme.","Moyenne : J’aimerais prendre le temps d’en parler.","En forme : Je me sens plutôt en forme pour en discuter.","Inconnue : Je ne sais pas encore comment je me sens aujourd’hui."]),
    ("SELON LE TEMPÉRAMENT FICTIF DU MOD",["Réservée : J’hésite un peu à aborder le sujet.","Directe : Je préfère en parler franchement.","Optimiste : Essayons de trouver une bonne suite."]),
    ("SELON LE BIEN-ÊTRE DU MOD",["Inférieur à 30 : J’aurais besoin de réconfort.","De 30 à 69 : aucune phrase supplémentaire.","À partir de 70 : Je me sens soutenue."]),
    ("PRÉFÉRENCE ET DÉCISION",["Je préférerais que l’enfant aille à la crèche.","ou : Je préférerais un placement.","Je sais que la décision finale vous revient ; je souhaite être écoutée."])
]
y=140
for titre,lignes in sections:
    h=52+len(lignes)*33
    d.rounded_rectangle((45,y,1290,y+h),radius=12,fill=(68,39,62),outline=(159,87,128),width=2)
    text(d,(65,y+12),titre,20,True,fill=(255,184,218))
    for j,ligne in enumerate(lignes): text(d,(75,y+45+j*33),'• '+ligne,19,width=1180)
    y+=h+16
text(d,(50,1105),"Textes provisoires ; personnalité native et rendu exact non validés.",18,fill=(216,201,213))
im.save(OUT/'27-dialogues-toutes-variantes.jpg',quality=90,optimize=True)
# Le texte du rapport est connu ; son apparence native n'a pas été capturée.
im=Image.new('RGB',(1335,1170),(31,20,32)); d=ImageDraw.Draw(im)
text(d,(50,35),"RAPPORT DE SOIRÉE — CONTENU PRÉVU",30,True,fill=(255,204,225))
text(d,(50,95),"Illustration textuelle : la mise en page native du jeu n’est pas connue ici.",21,width=1210)
d.rounded_rectangle((60,200,1275,540),radius=18,fill=(70,40,62),outline=(187,89,145),width=3)
text(d,(95,250),"Exemple de ligne ajoutée au rapport",26,True)
text(d,(95,325),"[Venus] Cocktails vendus : 2 ; recettes : 300.",28,width=1100)
text(d,(95,405),"Les ventes ne se font que pendant la soirée, si le suivi et l’économie réelle sont activés. La traite reste manuelle par fille.",21,width=1100)
text(d,(60,610),"La présentation et le déclenchement effectifs restent à vérifier dans le jeu.",20,width=1200)
im.save(OUT/'28-rapport-contenu-prevu.jpg',quality=90,optimize=True)
# Le menu de triche F8 est distinct du suivi grossesse/crèche.
im=Image.new('RGB',(1335,900),(32,28,34)); d=ImageDraw.Draw(im)
text(d,(40,35),"MAQUETTE — MENU DE TRICHE F8 SÉPARÉ",28,True,fill=(255,196,220))
text(d,(40,90),"Le fond du jeu n’est pas reproduit ; l’apparence Unity peut différer.",20)
d.rounded_rectangle((95,155,655,675),radius=8,fill=(65,59,65),outline=(185,170,181),width=2)
text(d,(112,170),"Venus Club - Triche (F8)",22,True)
for i,lab in enumerate(("Argent +1 000","Argent +10 000","Influence +10","Relations +10")):
    btn(d,120,215+i*65,505,50,lab,size=18)
text(d,(120,485),"Chargez une partie avant utilisation.",18)
btn(d,120,545,505,50,"Fermer",size=18)
text(d,(40,775),"Cet écran appartient au plugin de triche distinct, et non au suivi de grossesse.",19,width=1220)
im.save(OUT/'29-menu-triche-f8.jpg',quality=90,optimize=True)
print('Maquettes générées :',len(list(OUT.glob('*.jpg'))))
