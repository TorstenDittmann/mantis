# The Bridge Wakes

The code, vehicle conversion, riding pose, custom armor, graphics, exhaust, bridge, city, lighting, score and sound design were made for Mantis. The sample code uses the repository's MIT license. The third-party models, scans and field recordings below were released under [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/).

## Rider 07

- [Sport Motorcycle](https://tevy.dev/models/sport-motorcycle) by tevy, version 1, LOD 0. Art/superbike.glb contains the converted chassis, wheel and fork meshes. The kickstand and original muffler were removed. The paint, wet tires, aero panels, instruments, lights and exhaust are specific to this film.
- [Motorcycle Racer Character](https://mint.gg/free-3d-models/motorcycle-racer-character) from Mint. Art/suit.glb preserves the standing suit with modified colors and grain. Art/Racer.cs fits the suit to the motorcycle and replaces the original helmet and hands.
- [Black Motorcycle Helmet](https://mint.gg/free-3d-models/black-motorcycle-helmet) from Mint. Art/helmet.glb carries the striped livery, scuffs and water beads. The illuminated optics, number and hardware are separate additions.
- [Leather 001](https://ambientcg.com/view?id=Leather001) and [Metal 010](https://ambientcg.com/view?id=Metal010) by ambientCG, Lennart Demes. The leather normal and roughness maps add grain to the suit. The metal maps supply brushed parts and variation in the weathered finishes.

## Traffic and city

Art/traffic.glb combines five CC0 models by tevy, version 1. Each model was oriented to the road, scaled to metres and grouped by surface. The road vehicles use sample-specific paint, glass and lamp materials. The service panels, signal lights, rear trim and graphics in Art/Traffic.cs were made for the film.

- [City Taxi](https://tevy.dev/models/city-taxi), LOD 1
- [Family Sedan](https://tevy.dev/models/family-sedan), LOD 2
- [High-Roof Delivery Van](https://tevy.dev/models/delivery-van), LOD 1
- [Metro Train Car](https://tevy.dev/models/metro-train-car), LOD 2
- [Hover Car](https://tevy.dev/models/hover-car), LOD 2

Art/gantry.sculta is an original model under the repository's MIT license. The stacked streets, vent stacks, secondary traffic, tower silhouettes and crossings are original procedural scenery. Art/Interchange.cs models the two curved viaducts, stations and articulated passenger trains. Art/grid.glsl controls the power surge along the skyline.

Art/skyline.glb contains an original texture atlas created with OpenAI's built-in image generation tool. Its four surfaces depict apartments, offices, market stalls and industrial equipment. Only the market and industrial swatches are in use. Art/City.cs builds the residential galleries and rails, and Art/rooms.glsl renders the view into individual apartments and offices without an image atlas.

## Bridge and trim

Art/Bridge.cs and Art/Colossus.cs define an original six-limbed machine with sliding pistons, a segmented abdomen, wing cases, a moving jaw and an intake rotor. Tracking.cs animates the gaze and lateral sway. Armor.cs builds the removable plates and exposed fans and pumps. Salvo.cs launches the volley. Art/Collapse.cs builds the steel brace and the irregular concrete deck with exposed reinforcing bars. The rain, worn enamel, optical sensors and pressure waves use custom shaders. Reaction.cs and Afterburn.cs control the stumble and the ongoing effects of heat damage. RoadLitter.cs builds the loose paper, packaging, cans and fragments.

Art/Extract.cs selects three scanned materials from the First Light collection. It preserves the 1K image data as packed in samples/FirstLight/Art/maps.glb. Poly Haven released these textures under CC0 1.0.

- Metal Plate 02 https://polyhaven.com/a/metal_plate_02
- Brown Leather https://polyhaven.com/a/brown_leather
- Cliff Side https://polyhaven.com/a/cliff_side

License https://polyhaven.com/license

## Sound

[Art/SoundDesign.cs](Art/SoundDesign.cs) combines an original score with edited, layered and pitch-shifted recordings. [Sound.cs](Sound.cs) mixes the resulting 28 stereo stems and effects against the replay. The implosion and shock wave use original synthesized audio. The names below identify the Freesound high-quality MP3 previews used as inputs. All 17 recordings are [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/).

- `ninja.mp3` — [Kawasaki Ninja Burnout by Hurry_Joe33](https://freesound.org/people/Hurry_Joe33/sounds/428191/). The main exhaust loop joins four sweeps at matching crank angles. The engine stays on one loop through each gear change.
- `hornet.mp3` — [Honda Hornet 600 on board by martian](https://freesound.org/people/martian/sounds/181161/). The recording made inside the helmet provides the upper frequencies of the onboard engine.
- `rain.mp3` — [Raining In the City Ambience by RyanKingArt](https://freesound.org/people/RyanKingArt/sounds/607228/)
- `slam.mp3` — [Scrap metal dropping / crashing by SamsterBirdies](https://freesound.org/people/SamsterBirdies/sounds/587443/)
- `rock.mp3` — [Big falling debris (crash) by xkeril](https://freesound.org/people/xkeril/sounds/703247/)
- `creak.mp3` — [Metallic Groan by hinchinbrook](https://freesound.org/people/hinchinbrook/sounds/496836/)
- `roar.mp3` — [lion_growls.wav by stratcat322](https://freesound.org/people/stratcat322/sounds/270383/)
- `boom.mp3` — [Huge Explosion by florianreichelt](https://freesound.org/people/florianreichelt/sounds/459973/)
- `blast.mp3` — [Large explosion by SamsterBirdies](https://freesound.org/people/SamsterBirdies/sounds/592000/)
- `panel.mp3` — [Dropping sheet metal by SamsterBirdies](https://freesound.org/people/SamsterBirdies/sounds/587442/)
- `fall.mp3` — [Fall debris (crash) by xkeril](https://freesound.org/people/xkeril/sounds/703248/)
- `pass.mp3` — [Passing Car (Wet road) by Breviceps](https://freesound.org/people/Breviceps/sounds/462862/)
- `thunder.mp3` — [Thunder, Close by Fission9](https://freesound.org/people/Fission9/sounds/505113/)
- `bolt.mp3` — [Thunder clap.mp3 by Videoguy64](https://freesound.org/people/Videoguy64/sounds/690039/)
- `arc.mp3` — [Electric sparks by ihitokage](https://freesound.org/people/ihitokage/sounds/449719/)
- `jet.mp3` — [Jet Flyby by Roshambo40](https://freesound.org/people/Roshambo40/sounds/721250/)
- `air.mp3` — [Jet Flyby 1 by unfa](https://freesound.org/people/unfa/sounds/168079/)

The growl by stratcat322 also credits [roman_cgr’s original recording](https://freesound.org/people/roman_cgr/sounds/223978/).

## Browser

The web player includes the Mantis MIT license and the .NET license and third party notices. The premiere page uses Space Grotesk and DM Sans under their bundled OFL licenses.
