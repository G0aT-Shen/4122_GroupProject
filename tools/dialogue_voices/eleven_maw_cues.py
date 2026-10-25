"""Nonverbal performance directions; subtitle text is never synthesized as speech."""
import json
from eleven_deities_plan import OUT

INTENTS = [
    'a slow self-assured introduction', 'a possessive claim, settled and ominous',
    'attentively sensing living warmth', 'patiently waiting, utterly unhurried',
    'a hollow inquisitive rise, hungry curiosity', 'recognition of a familiar living presence',
    'an amused, probing question', 'close attentive listening',
    'recognizing a familiar visitor with quiet hunger', 'savoring living warmth',
    'a skeptical, knowing observation', 'listening closely to breathing',
    'a suspicious questioning rise', 'noticing warmth beneath cold metal',
    'a low observation, hungry but restrained', 'a slow transactional challenge',
    'a probing questioning rise', 'a hollow disbelieving question',
    'a patient observation of repeated effort', 'a questioning rise, expectant',
    'a slow dry observation', 'a short dark acknowledgment',
    'sensing a waterlogged breath, dry vocal texture', 'a probing skeptical question',
    'quiet recognition, ominously knowing', 'a brief settled acknowledgment',
    'a low insistent observation with a brief internal pause', 'a restrained inviting question',
    'a patient, knowing observation', 'a hollow expectant question',
    'noticing a fallen rival, quiet satisfaction', 'a short predatory question',
    'a prolonged possessive observation', 'dismissing an offering, then sensing warmth',
    'recognizing the scent of blood, restrained hunger', 'noticing a tightly held breath',
    'patient listening, eerie stillness', 'an alert low response to a distant vibration',
    'steady recognition of a familiar hand', 'dry weary hunger',
    'a patient skeptical observation', 'a questioning rise as the visitor departs',
    'a low triumphant acknowledgment', 'a short expectant invitation',
    'noticing a desperate grip, quiet interest', 'a dry settled observation',
    'cold recognition of mortality, entirely unsentimental', 'sensing a living wound',
    'an unsentimental low observation of grief', 'a quiet possessive reminder',
    'a slow acknowledgment of a decisive act', 'an alert curious observation',
    'listening to a living breath after a mechanism falls silent', 'skeptical dry amusement',
    'sensing warm life beneath another presence', 'a restrained predatory welcome',
    'recognition with patient hunger', 'a short familiar acknowledgment',
    'cold knowledge of death while sensing living warmth', 'recognition of blood, quiet interest',
    'a slow contrast between cold surroundings and living warmth', 'close observation of a living speaker',
    'suspicious interest beneath a cold presence', 'a short settled observation',
    'recognizing a returning chill, dry rasp only', 'a short inviting upward turn',
    'unsentimental recognition of mortality', 'a brief dismissive refusal',
    'listening after a distant mechanism stops', 'a possessive low reminder',
    'sensing warm life under a cold covering', 'a short knowing acknowledgment',
    'recognizing two familiar presences together', 'a quiet counting acknowledgment',
    'coldly observing a bereaved visitor', 'a short hungry refusal',
    'a settled observation after a final closure', 'close attentive listening to a living breath',
]

def main():
    path = OUT/'production-plan.json'
    plan = json.loads(path.read_text(encoding='utf-8'))
    entries = [e for e in plan['entries'] if e['role']=='maw' and 'existing_resource' not in e]
    assert len(entries) == len(INTENTS) == 78
    cues = []
    for entry, intent in zip(entries, INTENTS):
        duration = 1.5 if len(entry['text']) < 8 else 2 if len(entry['text']) < 14 else 2.5
        prompt = ('Charon from Hades (2020) as a timbre reference: an ancient inhuman boatman gives one slow, hollow, breath-driven groan. '
                  'Vast dark resonance, continuous dry sandpaper rasp. Weary, intelligent, uncanny, restrained. '
                  + intent[0].upper()+intent[1:]+'. '
                  'Open flowing rasp; no vocal-fry pops, bubbles, gurgling or squeezed human bass. '
                  'Isolated creature vocal, no words in any language, music, ambience or echo.')
        entry['duration_seconds'] = duration
        entry['nonverbal_intent'] = intent
        entry['sfx_prompt'] = prompt
        cues.append({'number':entry['number'], 'id':entry['id'], 'duration':duration, 'intent':intent, 'prompt':prompt})
    plan['maw_settings'] = {'model_ui':'v3', 'prompt_influence':.6, 'loop':False,
                            'prompt_enhancement':False, 'public_explore':False,
                            'identity_reference':'Existing approved original and exact original timbre description. No TTS voice ID exists.',
                            'estimated_credits':sum(c['duration'] for c in cues)*40,
                            'selection':'One selected result per cue; UI creates four automatically. Candidate 1 is the default pending listening.'}
    path.write_text(json.dumps(plan,ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
    (OUT/'maw-cues.json').write_text(json.dumps(cues,ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
    print(json.dumps({'new_cues':len(cues),'seconds':sum(c['duration'] for c in cues),'estimated_credits':sum(c['duration'] for c in cues)*40}))

if __name__ == '__main__': main()
