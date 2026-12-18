"""Read back the baked Unity assets and verify geometry, references and the audio loop."""
import collections
import hashlib
import json
import math
from pathlib import Path
import re
import struct
import tempfile
import wave

from mesh_asset import PROJECT, MODELS, DISC
import audio_gen


def read_mesh(path):
    s = path.read_text()
    def raw(key):
        return bytes.fromhex(re.search(key + ': ([0-9a-f]+)', s)[1])
    vertices = list(struct.iter_unpack('<8f', raw('_typelessdata')))
    assert len(vertices) == int(re.search('m_VertexCount: ([0-9]+)', s)[1])
    indices = raw('m_IndexBuffer')
    for v in vertices:
        assert all(map(math.isfinite, v))
        assert abs(math.hypot(*v[3:6]) - 1) < 0.0001
    parts = []
    offset = base = 0
    headers = re.findall(r'firstByte: (\d+)\s+indexCount: (\d+)\s+topology: 0\s+baseVertex: (\d+)\s+firstVertex: (\d+)\s+vertexCount: (\d+)', s)
    for header in headers:
        pos, count, first, start, length = map(int, header)
        assert pos == offset and first == start == base and count % 3 == 0
        faces = list(struct.iter_unpack('<3H', indices[pos:pos + count*2]))
        assert max(map(max, faces)) < length
        parts.append((vertices[base:base + length], faces))
        offset += count*2
        base += length
    assert offset == len(indices) and base == len(vertices)
    return parts


def guid(path):
    return re.search(r'^guid: (\w+)', Path(str(path)+'.meta').read_text(), re.M)[1]


def verify(path, counts, prefab, mats):
    data = read_mesh(path)
    assert [len(f) for v, f in data] == counts
    edges = collections.Counter()
    for vertices, tris in data:
        for tri in tris:
            a,b,c = (vertices[i][:3] for i in tri)
            x,y,z = (p-q for p,q in zip(b,a))
            u,v,w = (p-q for p,q in zip(c,a))
            assert math.hypot(y*w-z*v, z*u-x*w, x*v-y*u) > 1e-9
            edges.update(((a,b),(b,c),(c,a)))
    assert all(n == 1 and edges[b,a] == 1 for (a,b),n in edges.items())
    p = PROJECT / ('Prefabs/'+prefab+'.prefab')
    s = p.read_text()
    assert guid(path) in s
    bound = re.findall(r'fileID: 2100000, guid: (\w+)',s)
    assert bound == [guid(PROJECT/('Art/'+m+'.mat')) for m in mats]
    print(path.name, counts, 'triangles. Closed surfaces, unit normals, consistent winding and material references.')
    return data


def verify_lining(scene):
    mesh = MODELS / 'Vessel/vessel_wall_inner.mesh'
    assert scene.count(guid(mesh)) >= 2, 'Expected the lining renderer and mesh collider'
    (vertices, faces), = read_mesh(mesh)
    edges = collections.Counter()
    caps = [0, 0]
    for indices in faces:
        a, b, c = (vertices[i][:3] for i in indices)
        edges.update(((a,b),(b,c),(c,a)))
        if max(a[2], b[2], c[2]) < 0.5:
            caps[0] += 1
        if min(a[2], b[2], c[2]) > 59.5:
            caps[1] += 1
    assert min(caps) > 0, 'Missing vessel end cap'
    assert all(n == 1 and edges[b,a] == 1 for (a,b), n in edges.items()), 'Open lining or inconsistent winding'
    print('Closed lining, paired edges across UV seams, cap triangles:', caps)


def main():
    scene=(PROJECT/'Scenes/VesselMicroWorld.unity').read_text()
    verify_lining(scene)
    assert guid(DISC) in scene and guid(MODELS/'Plaque/plaque_blob.mesh') in scene
    for name in ('Plaque/Plaque','Molecules/PCSK9'):
        assert guid(PROJECT/('Prefabs/'+name+'.prefab')) in scene
    verify(DISC,[192],'BloodCells/RedBloodCell',['Materials/RedBloodCell'])
    cpk=verify(MODELS/'Imported/PCSK9/pcsk9_cpk.mesh',[87296,25824,26528,1088],
               'Molecules/PCSK9',['Models/Imported/PCSK9/cpk_'+k for k in 'CNOS'])
    assert sum(len(v)//18 for v,t in cpk) == 4398
    verify(MODELS/'Plaque/plaque_section.mesh',[672,288,144],
           'Plaque/Plaque',['Materials/Plaque','Materials/PlaqueLipid','Materials/PlaqueCalcium'])
    mat=(PROJECT/'Art/Materials/Endothelium.mat').read_text()
    assert guid(PROJECT/'Art/Textures/endothelium_cells.png') in mat
    assert guid(PROJECT/'Art/Shaders/VesselWss.shader') in mat
    assert 'm_Scale: {x: 6, y: 9}' in mat
    for name in ('NORMAL','DISEASED'):
        state=json.loads((PROJECT/f'Data/Simulation/{name.lower()}_state.json').read_text())
        assert state['showPlaque']==(name=='DISEASED')
    entities=json.loads((PROJECT/'Data/Medical/entities.json').read_text())['entities']
    author=(PROJECT/'Editor/MedicalDataContent.cs').read_text()
    assert all(e['knowledge']['description'] in author for e in entities if e['id'] in ('pcsk9','plaque'))
    wav=PROJECT/'Audio/Ambience/ambience_vessel.wav'
    # The loop is created at runtime. A second, baked source would play it twice.
    opening = PROJECT.parent/'Resources/VesselOverture.wav'
    with wave.open(str(opening)) as intro:
        assert (intro.getnchannels(),intro.getsampwidth(),intro.getframerate(),intro.getnframes())==(2,2,44100,44100*48)
    icon = PROJECT/'Art/VesselExplorer.png'
    assert struct.unpack('>II', icon.read_bytes()[16:24]) == (1024,1024)
    settings = (PROJECT.parents[1]/'ProjectSettings/ProjectSettings.asset').read_text()
    assert 'm_Icon: {fileID: 2800000, guid: ' + guid(icon) in settings
    catalog = (PROJECT/'Data/AudioCatalog.asset').read_text()
    assert 'vesselAmbience: {fileID: 8300000, guid: ' + guid(wav) in catalog
    loops = [guid(wav), guid(PROJECT/'Audio/Ambience/ambience_lab.wav')]
    for current in ((PROJECT/'Scenes/MedicalLab.unity').read_text(), scene):
        assert not any(clip in current for clip in loops)
        assert '  m_Name: Ambience\n' not in current
        assert 'VesselExplorer.Core.SfxPlayer' in current and 'VesselExplorer.Core.HapticsFeedback' in current
        for source in re.findall(r'^AudioSource:\n(.*?)(?=^--- !u!|\Z)', current, re.S | re.M):
            assert '  Loop: 1\n' not in source
            assert '  m_PlayOnAwake: 1\n' not in source
    assert re.search(r'voiceSource: \{fileID: [1-9]\d*\}', scene)
    print('App icon, opening music and vessel audio references OK. No duplicate baked loops.')
    with tempfile.TemporaryDirectory() as scratch:
        audio_gen.gen_vessel(scratch)
        assert wav.read_bytes()==(Path(scratch)/wav.name).read_bytes()
    with wave.open(str(wav)) as audio:
        assert (audio.getnchannels(),audio.getsampwidth(),audio.getframerate(),audio.getnframes())==(2,2,44100,529200)
        samples=list(struct.iter_unpack('<hh',audio.readframes(audio.getnframes())))
    assert max(abs(x) for frame in samples for x in frame)<32767
    jumps=[]
    for ch in range(2):
        steps=sorted(abs(b[ch]-a[ch]) for a,b in zip(samples,samples[1:]))
        jump=abs(samples[-1][ch]-samples[0][ch])
        assert jump<steps[int(.99*len(steps))]
        jumps.append(jump)
    beats=audio_gen.heartbeat()
    peaks=[]
    for i in range(11):
        start=round(.25*44100+i*len(beats)/11)
        peaks.append(max(map(abs,beats[start:start+18000])))
    assert max(peaks)==min(peaks)>0
    print('Scene, material and catalog references OK. Loop boundary deltas in int16 units', jumps)
    print('Audio 12 s, 2 channels, all 11 heartbeat stem peaks equal. SHA-256',hashlib.sha256(wav.read_bytes()).hexdigest())


if __name__=='__main__':
    main()
