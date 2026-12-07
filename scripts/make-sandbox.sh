rm -rf /tmp/sbx; S=/tmp/sbx/home; mkdir -p $S/Downloads $S/Desktop $S/Documents/Work $S/Pictures/Screenshots $S/Pictures/Holiday $S/Videos $S/Music $S/Documents/EmptyA/EmptyB $S/Documents/WithGit/.git
cd $S
head -c 200000 /dev/urandom > Downloads/setup-installer.exe; head -c 90000 /dev/urandom > Downloads/archive.zip; echo hi > Downloads/note.txt
head -c 150000 /dev/urandom > Desktop/old-report-copy.bin
truncate -s 600M Videos/huge-recording.mkv
head -c 50000 /dev/urandom > Documents/Work/ancient-notes.dat; touch -d "2019-01-01" Documents/Work/ancient-notes.dat
head -c 50000 /dev/urandom > Documents/Work/thesis-final.docx
head -c 120000 /dev/urandom > Documents/Work/budget.xlsx; cp Documents/Work/budget.xlsx "Downloads/budget (1).xlsx"; cp Documents/Work/budget.xlsx Desktop/budget-copy.xlsx
head -c 80000 /dev/urandom > Music/song.mp3; cp Music/song.mp3 Downloads/song-dup.mp3
magick -size 800x600 gradient:blue-orange -swirl 90 Pictures/Holiday/beach.png
magick Pictures/Holiday/beach.png -resize 400x300 Pictures/Holiday/beach-small.png
magick Pictures/Holiday/beach.png -attenuate 0.05 +noise Gaussian -quality 90 Pictures/Holiday/beach-noisy.jpg
magick -size 800x600 plasma:red-black Pictures/Holiday/mountain.png
magick -size 1920x1080 gradient:white-gray "Pictures/Screenshots/Screenshot 2026-01-02 101010.png"
magick -size 1920x1080 gradient:gray-black "Pictures/Screenshots/Screenshot 2026-01-03 111111.png"
