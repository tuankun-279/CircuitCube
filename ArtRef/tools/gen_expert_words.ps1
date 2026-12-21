# Generates the 1.6.0 Expert words (de PROFI, es EXPERTO, it ESPERTO, ja 達人, ko 고수) with Codex CLI
# (chatgpt-art-pipeline step 2), in the gold neon outline style of the current EXPERT / XUẤT SẮC words.
# Usage (from the project folder): powershell -ExecutionPolicy Bypass -File ArtRef\tools\gen_expert_words.ps1
# Writes the Codex log to ArtRef\raw40_expert_words.log; copy the image it names to ArtRef\raw40_expert_words.png.
$prompt = "Use the imagegen skill with the built-in image_gen tool to generate one image. " +
  "Word art for a mobile puzzle game's result card: five separate words, each on its own row, centred, with very wide black gaps between the rows so each word can be cut out alone. " +
  "Row 1: PROFI. Row 2: EXPERTO. Row 3: ESPERTO. Row 4: the Japanese word 達人. Row 5: the Korean word 고수. " +
  "Spell every word exactly as given, letter for letter, and draw the Japanese and Korean characters correctly with their exact strokes. " +
  "Style: copy the lettering style of the reference image exactly: wide, geometric, squared sci-fi capitals (like the Audiowide typeface), each letter a dark brown-black fill (#3A2300) with a thin bright cream outline (#FFF1C2) and a warm golden neon glow around it (#FFC94D fading to orange #FF9F1C). " +
  "For the Japanese and Korean words use the same treatment with a bold, squared, geometric brush so they match the Latin words in weight and height. " +
  "All five words the same letter height as each other, letters evenly spaced. Ignore the diagonal white shine streaks in the reference; draw no shine. " +
  "Use the reference image only as a style guide; do not copy the words EXPERT or XUAT SAC. " +
  "Output one portrait image, 1024x1536. Pure flat black background (#000000). No other text, no logos, no UI, no watermark. " +
  "Do not edit any files; just generate the image and print its saved path."
codex exec --skip-git-repo-check $prompt -i "ArtRef\ref_expert_words.png" *> "ArtRef\raw40_expert_words.log"
Get-Content "ArtRef\raw40_expert_words.log" -Tail 5
