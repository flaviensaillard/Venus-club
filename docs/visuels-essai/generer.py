#!/usr/bin/env python3
"""Vingt maquettes explicatives générées depuis les ressources et les libellés du mod.
Ce ne sont ni des captures de jeu, ni des sorties d'Ollama. Pillow est requis.
"""
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont, ImageOps

ROOT = Path(__file__).resolve().parents[2]
OUT = Path(__file__).resolve().parent
FONT = '/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf'
BOLD = '/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf'
W, H = 1568, 882

def font(n, bold=False): return ImageFont.truetype(BOLD if bold else FONT, n)
def label(d, x, y, text, size=18, bold=False, color='#f7eff6'):
    d.text((x, y), text, font=font(size, bold), fill=color)
def wrapped(d, x, y, text, width, size=20, color='#f7eff6', spacing=7):
    lines=[]; line=''
    for word in text.split():
        new=(line+' '+word).strip()
        if line and d.textlength(new,font=font(size)) > width: lines.append(line); line=word
        else: line=new
    if line: lines.append(line)
    for i, line in enumerate(lines): label(d,x,y+i*(size+spacing),line,size,color=color)

def button(d, x, y, w, h, text, selected=False, size=17):
    d.rounded_rectangle((x,y,x+w,y+h), 3, fill='#e9408f' if selected else '#554a55', outline='#b48aa3', width=1)
    f=font(size,True); b=d.textbbox((0,0),text,font=f)
    d.text((x+(w-(b[2]-b[0]))/2,y+(h-(b[3]-b[1]))/2-b[1]),text,font=f,fill='#fff6fc')

def badge(im, name, x, y, size=38):
    img=Image.open(ROOT/'assets-mod'/'logos'/(name+'.png')).convert('RGBA')
    img.thumbnail((size,size),Image.Resampling.LANCZOS); im.paste(img,(x+(size-img.width)//2,y+(size-img.height)//2),img)

def stamp(im, title):
    d=ImageDraw.Draw(im);d.rectangle((0,0,W,43),fill='#171219')
    label(d,20,10,'MAQUETTE — '+title+' • pas une capture du jeu',18,True,'#ffe0ef')

def blank_avatar(d, x, y, w=75, h=100):
    d.rectangle((x,y,x+w,y+h),fill='#403a41',outline='#b2a0ad')
    label(d,x+7,y+h//2-10,'Portrait',12,color='#d1c5ce')

def tab(tab):
    im=Image.new('RGB',(W,H),'#242128'); d=ImageDraw.Draw(im)
    d.rectangle((340,90,1230,810),fill='#15051a')
    path=ROOT/'assets-mod'/('creche.jpg' if tab=='Crèche' else 'cabinet-medical.jpg')
    im.paste(ImageOps.fit(Image.open(path).convert('RGB'),(870,700),method=Image.Resampling.LANCZOS),(350,100))
    veil=Image.new('RGBA',(820,630),(20,5,26,190)); im.paste(veil,(375,130),veil)
    d=ImageDraw.Draw(im);label(d,400,140,'Suivi du club — version expérimentale',23,True)
    button(d,1110,140,60,40,'X',True,20)
    for x,t in ((400,'Grossesses'),(660,'Lactation'),(920,'Crèche')):button(d,x,190,230,55,t,t==tab,20)
    label(d,400,255,'Données du mod • exemple',16)
    return im

def office(title, spoken, options, input_text=''):
    im=Image.new('RGB',(W,H),'#242128');d=ImageDraw.Draw(im)
    d.rounded_rectangle((176,110,525,525),5,fill='#302c33',outline='#8a7c88',width=2)
    label(d,220,245,'PORTRAIT EN PIED',22,True,'#c9bdc7');label(d,240,280,'DE LA FILLE',22,True,'#c9bdc7')
    label(d,215,322,'rendu natif à vérifier',16,color='#b8aab6')
    label(d,670,280,'BUREAU DU JEU',24,True,'#a89ca6');label(d,616,319,'fond natif non disponible ici',18,color='#a89ca6')
    d.rounded_rectangle((75,535,1493,845),5,fill='#241628',outline='#b28ba3',width=2)
    label(d,105,555,'Personnage exemple',22,True);button(d,1300,555,155,42,'Plus tard')
    wrapped(d,105,605,spoken,1280,20)
    d.rectangle((105,688,1135,722),fill='#eee7eb',outline='#d7c4d0')
    label(d,115,693,input_text or 'Réponse libre au personnage…',18,color='#302630');button(d,1150,684,220,43,'Répondre')
    for i,opt in enumerate(options): button(d,105+i*440,730,410,60,opt,size=16)
    label(d,105,806,'Sauvegardez sur le slot chargé pour conserver cette discussion.',15,color='#d0bccb')
    stamp(im,title); return im

def save(im,name): im.save(OUT/(name+'.jpg'),quality=90,optimize=True,progressive=True)

# Les écrans de suivi reprennent les images, onglets et commandes du mod.
im=tab('Grossesses');d=ImageDraw.Draw(im);button(d,400,295,230,45,'Suivi : DÉSACTIVÉ',True);label(d,400,355,'Personnages confirmés adultes : 1',20,True);label(d,400,387,'Suivi désactivé.',17);blank_avatar(d,400,455);label(d,488,455,'Personnage exemple',20,True);label(d,488,487,'Aucun suivi en cours',17);button(d,488,517,200,35,'Pilule : oui');stamp(im,'01 — activation du suivi');save(im,'01-activation-suivi')
im=tab('Grossesses');d=ImageDraw.Draw(im);button(d,400,295,230,45,'Suivi : ACTIVÉ',True);label(d,400,355,'Personnages confirmés adultes : 1',20,True);label(d,400,385,'Suivi expérimental activé. Sauvegardez après modification.',16);badge(im,'femme-enceinte',400,411);badge(im,'tire-lait',790,411);d=ImageDraw.Draw(im);label(d,445,420,'× 1');label(d,625,420,'Repos : 0');label(d,835,420,'× 0');blank_avatar(d,400,455);label(d,488,455,'Personnage exemple',20,True);label(d,488,487,'Suivi : 4 jours restants');button(d,488,517,200,35,'Pilule : oui');button(d,488,560,205,34,'Message de suivi !');button(d,488,710,270,30,'Envisager une interruption',size=14);button(d,765,710,205,30,'Discuter');stamp(im,'02 — suivi de grossesse');save(im,'02-grossesse')
im=office('03 — discussion de grossesse',"Patron… je suis enceinte. J'ai fait une erreur avec un client, et j'aimerais qu'on en parle.",[]);d=ImageDraw.Draw(im);d.rectangle((100,680,1450,837),fill='#241628');d.rectangle((105,715,1105,753),fill='#eee7eb',outline='#d7c4d0');label(d,115,723,'Dis-moi ce qui te préoccupe.',18,color='#302630');button(d,1120,715,210,38,'Envoyer');button(d,105,765,300,43,'Soutenir (bien-être du mod)',size=15);button(d,420,765,340,43,"Parlons d'une interruption.",size=15);button(d,775,765,300,43,'On en reparlera.',size=15);button(d,1135,790,220,40,'Autre sujet',size=15);save(im,'03-dialogue-grossesse')
save(office('04 — demande de repos',"Patron, je suis crevée. J'ai besoin de repos, pas d'une pression de plus pour travailler.",['Lui accorder du repos','Faire pression pour travailler']),'04-demande-repos')
save(office('05 — demande d’aide',"J'aurais besoin d'un coup de pouce financier, patron. Est-ce que tu peux m'aider ?",['Proposer une aide financière','Refuser l’aide']),'05-demande-aide')
im=office('06 — confirmation d’aide',"J'aurais besoin d'un coup de pouce financier, patron.",[]);d=ImageDraw.Draw(im);d.rectangle((100,680,1400,816),fill='#241628');label(d,105,690,'Verser une aide : 200 $ depuis l’argent du club ?',20);button(d,105,760,350,50,'Confirmer le versement');button(d,490,760,350,50,'Annuler');save(im,'06-confirmer-aide')
save(office('07 — promesse de repos',"Tu m'avais promis du repos, patron. Tu vas tenir parole ou me raconter encore des conneries ?",['Tenir ma promesse','Revenir sur ma parole']),'07-promesse-repos')
im=tab('Grossesses');d=ImageDraw.Draw(im);button(d,400,295,230,45,'Suivi : ACTIVÉ',True);label(d,400,355,'Personnages confirmés adultes : 1',20,True);blank_avatar(d,400,455);label(d,488,455,'Personnage exemple',20,True);label(d,488,487,'Suivi : 0 jours restants');button(d,488,630,145,34,'Crèche');button(d,638,630,145,34,'Placement');button(d,788,630,115,34,'Annuler');button(d,488,669,415,34,'Confirmer : naissance, crèche');stamp(im,'08 — choix après naissance');save(im,'08-naissance')
im=tab('Lactation');d=ImageDraw.Draw(im);label(d,400,315,'Lactation',20,True);label(d,400,347,'Collectez le lait pour chaque fille, puis préparez les cocktails.');button(d,400,393,340,36,'Activer ventes et bonus réels');blank_avatar(d,400,440,70,95);label(d,488,440,'Personnage exemple',20,True);label(d,488,470,'Lactation : 4 jours restants.');label(d,488,500,'Lait : 2/5  |  Cocktails virtuels : 1');badge(im,'tire-lait',1071,444);d=ImageDraw.Draw(im);button(d,488,530,190,34,'Traite manuelle');button(d,688,530,230,34,'Préparer un cocktail');stamp(im,'09 — lactation');save(im,'09-lactation')
save(office('10 — choix autour du lait',"Pour le lait, patron, je ne veux pas que tu décides à ma place. Écoute-moi avant d'en faire un commerce.",['Respecter son refus','Faire pression pour la collecte']),'10-choix-lait')
im=tab('Crèche');d=ImageDraw.Draw(im);label(d,400,315,'Crèche',20,True);label(d,400,347,'Enfants accueillis et décisions de la crèche.');label(d,400,393,'Frais de crèche automatiques ; aucun débit si la crèche est vide.');label(d,400,440,'Personnage exemple',20,True);label(d,400,470,'Naissances : 3   |   Crèche : 2   |   Placements : 1   |   Interruptions : 0');label(d,400,510,'Détails connus :');badge(im,'bebe-fille',555,500);badge(im,'bebe-garcon',705,500);badge(im,'bebes-jumeaux',855,500);d=ImageDraw.Draw(im);label(d,600,509,'× 1');label(d,750,509,'× 2');label(d,900,509,'× 1');button(d,400,552,205,34,'Voir le bulletin');stamp(im,'11 — crèche');save(im,'11-creche')
im=tab('Crèche');d=ImageDraw.Draw(im);label(d,400,315,'Crèche',20,True);label(d,400,347,'Enfants accueillis et décisions de la crèche.');label(d,400,393,'Frais de crèche automatiques ; aucun débit si la crèche est vide.');label(d,400,440,'Personnage exemple',20,True);label(d,400,470,'Crèche : 1  |  Placements : 1');button(d,400,585,290,34,'Accueillir un enfant en crèche');button(d,700,585,300,34,'Placer un enfant hors crèche');button(d,400,635,390,38,'Confirmer : un enfant en crèche');button(d,800,635,120,38,'Annuler');stamp(im,'12 — transfert en crèche');save(im,'12-transfert-creche')
im=tab('Crèche');d=ImageDraw.Draw(im);label(d,400,315,'Crèche',20,True);label(d,400,347,'Enfants accueillis et décisions de la crèche.');label(d,400,440,'Personnage exemple',20,True);button(d,400,505,205,34,'Voir le bulletin');wrapped(d,400,555,"L'équipe propose un atelier de dessin. Que décidez-vous ? Aucun frais supplémentaire pour ce bulletin.",650,18);button(d,400,630,290,34,"Accepter l'atelier");button(d,700,630,290,34,"Reporter l'atelier");stamp(im,'13 — bulletin de crèche');save(im,'13-bulletin-creche')
save(office('14 — avertissement',"Patron, ce client met une collègue mal à l'aise. Fais quelque chose avant qu'il ne dépasse les bornes.",['Prendre son avertissement au sérieux','Ignorer son avertissement']),'14-avertissement')
save(office('15 — plainte au bureau',"Le client a dépassé mes limites. Je te le dis clairement : je ne veux pas qu'il s'en tire comme ça.",['La soutenir','Ignorer sa plainte','Étouffer l’affaire']),'15-plainte')
save(office('16 — retour du client',"Patron, ce client veut revenir au club. Après ce que je t'ai dit, qu'est-ce que tu comptes faire ?",['Lui interdire le club','Le laisser revenir','Le protéger contre paiement']),'16-retour-client')
save(office('17 — révélation',"Elle m'a parlé de sa plainte. Tu étais au courant et tu l'as laissé revenir ?",['Reconnaître que je savais','L’accuser de mentir']),'17-deuxieme-plainte')
save(office('18 — diviser pour régner',"Tu veux que je balance une collègue pour avoir ta faveur ? Tu me prends vraiment pour qui ?",['Renoncer au marché','Offrir 200 $ contre une accusation']),'18-diviser')
save(office('19 — surveillance',"J'ai remarqué des choses bizarres. Tu nous surveilles en douce, patron ?",['Renoncer à la surveillance','Activer la surveillance']),'19-surveillance')
im=tab('Grossesses');d=ImageDraw.Draw(im);button(d,400,295,230,45,'Suivi : ACTIVÉ',True);label(d,400,355,'Personnages confirmés adultes : 1',20,True);blank_avatar(d,400,455);label(d,488,455,'Personnage exemple',20,True);label(d,488,487,'Aucun suivi en cours');button(d,488,517,200,35,'Pilule : oui');button(d,700,517,260,35,'Rendre ses papiers');label(d,488,690,'Rapport : falsifié ; responsabilité : personnage exemple',16);label(d,488,715,'Registre : conforme ; responsabilité : patron',16);stamp(im,'20 — documents et rapport');save(im,'20-documents-rapport')
print('20 maquettes JPEG créées dans',OUT)
