#!/usr/bin/env python3
"""Maquettes explicatives du placement des logos : ce ne sont pas des captures Unity."""
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont, ImageOps

BASE = Path(__file__).resolve().parents[2]
OUT = Path(__file__).resolve().parent
F = '/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf'
FB = '/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf'
WHITE = (247, 241, 246)
def font(size, bold=False): return ImageFont.truetype(FB if bold else F, size)
def text(d, xy, value, size=16, bold=False, fill=WHITE): d.text(xy, value, font=font(size,bold), fill=fill)
def button(d, x, y, w, h, label, style='inner', size=16):
    fill = {'inner': (83,75,82), 'pink': (166,13,92), 'active': (238,66,148)}[style]
    d.rectangle((x,y,x+w,y+h), fill=fill, outline=(190,140,165))
    f=font(size,style!='inner'); b=d.textbbox((0,0),label,font=f)
    d.text((x+(w-(b[2]-b[0]))/2,y+(h-(b[3]-b[1]))/2-b[1]),label,font=f,fill=WHITE)
def base(tab):
    im=Image.new('RGB',(1568,882),(33,28,35)); d=ImageDraw.Draw(im)
    d.rectangle((340,90,1230,810),fill=(21,5,26))
    path=BASE/'assets-mod'/('creche.jpg' if tab=='Crèche' else 'cabinet-medical.jpg')
    bg=ImageOps.fit(Image.open(path).convert('RGB'),(870,700),method=Image.Resampling.LANCZOS)
    im.paste(bg,(350,100)); veil=Image.new('RGBA',(820,630),(20,5,26,184)); im.paste(veil,(375,130),veil)
    d=ImageDraw.Draw(im);text(d,(400,140),'Suivi du club — version expérimentale',23,True)
    button(d,1110,140,60,40,'X','pink',20)
    for x,title in ((400,'Grossesses'),(660,'Lactation'),(920,'Crèche')): button(d,x,190,230,55,title,'active' if title==tab else 'pink',20)
    text(d,(400,255),'Réglages du mod chargés.',16,True)
    return im
def icon(im,name,x,y,size=42):
    picture=Image.open(BASE/'assets-mod'/'logos'/(name+'.png')).convert('RGBA')
    picture.thumbnail((size,size),Image.Resampling.LANCZOS)
    im.paste(picture,(int(x+(size-picture.width)/2),int(y+(size-picture.height)/2)),picture)
def avatar(d,x,y,w=75,h=100):
    d.rectangle((x,y,x+w,y+h),fill=(65,57,66),outline=(172,159,169));text(d,(x+4,y+35),'Portrait',13);text(d,(x+8,y+53),'absent',13)
def finish(im,name):
    crop=im.crop((340,90,1230,810)); result=Image.new('RGB',(890,780),(22,17,23));result.paste(crop,(0,36));d=ImageDraw.Draw(result)
    text(d,(14,8),'MAQUETTE EXPLICATIVE — pas une capture du jeu',16,True,(255,194,219))
    text(d,(14,756),'Données fictives • portrait non fourni • rendu Unity non vérifié',14,False,(205,190,202))
    result.resize((1335,1170),Image.Resampling.LANCZOS).save(OUT/name,quality=90,optimize=True)

# Zone Grossesses (400,355,750,375), premier élément en haut de la liste.
im=base('Grossesses'); d=ImageDraw.Draw(im);button(d,400,295,230,45,'Suivi : ACTIVÉ','pink',18)
text(d,(400,355),'Personnages confirmés adultes : 1',20,True)
text(d,(400,385),'Suivi expérimental activé. Sauvegardez après modification.',16)
icon(im,'femme-enceinte',400,411);icon(im,'tire-lait',790,411);d=ImageDraw.Draw(im)
text(d,(445,420),'× 1');text(d,(625,420),'Repos : 0');text(d,(835,420),'× 0')
avatar(d,400,455);text(d,(488,455),'Personnage exemple',20,True);text(d,(488,487),'Suivi : 4 jours restants');button(d,488,517,200,35,'Pilule : oui');button(d,488,560,205,34,'Message de suivi !');button(d,488,710,270,20,'Envisager une interruption',size=13);button(d,765,710,205,20,'Discuter',size=13)
finish(im,'01-suivi-grossesses.jpg')

# Zone Lactation (400,315,750,415). Exemple postnatal.
im=base('Lactation');d=ImageDraw.Draw(im);text(d,(400,315),'Lactation',20,True);text(d,(400,347),'Collectez le lait pour chaque fille, puis préparez les cocktails.')
button(d,400,393,340,36,'Activer ventes et bonus réels'); avatar(d,400,440,70,95);text(d,(488,440),'Personnage exemple',20,True)
text(d,(488,470),'Lactation : 4 jours restants.');text(d,(488,500),'Lait : 2/5  |  Cocktails virtuels : 1');icon(im,'tire-lait',1071,444)
d=ImageDraw.Draw(im);button(d,488,530,190,34,'Traite manuelle');button(d,688,530,230,34,'Préparer un cocktail');text(d,(488,572),'Les ventes automatiques nécessitent l’économie réelle expérimentale.')
finish(im,'02-lactation.jpg')

# Les quantités fille/garçon désignent les naissances détaillées connues.
im=base('Crèche');d=ImageDraw.Draw(im);text(d,(400,315),'Crèche',20,True);text(d,(400,347),'Enfants accueillis et décisions de la crèche.')
text(d,(400,393),'Frais de crèche automatiques ; aucun débit si la crèche est vide.');text(d,(400,440),'Personnage exemple',20,True)
text(d,(400,470),'Naissances : 3   |   Crèche : 2   |   Placements : 1   |   Interruptions : 0')
text(d,(400,510),'Détails connus :')
for name,x in [('bebe-fille',555),('bebe-garcon',705),('bebes-jumeaux',855)]:icon(im,name,x,500)
d=ImageDraw.Draw(im);text(d,(600,509),'× 1');text(d,(750,509),'× 2');text(d,(900,509),'× 1 grossesses')
button(d,400,552,205,34,'Voir le bulletin');text(d,(615,552),'Exemple : un bulletin de suivi est disponible.')
button(d,400,710,290,20,'Accueillir un enfant en crèche',size=13);button(d,700,710,300,20,'Placer un enfant hors crèche',size=13)
finish(im,'03-creche.jpg')
print('3 maquettes JPEG créées dans',OUT)
