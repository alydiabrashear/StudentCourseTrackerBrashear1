const qs = s => document.querySelector(s);
const qsa = s => document.querySelectorAll(s);

async function fetchJson(url, opts) {
  const r = await fetch(url, opts);
  if (!r.ok) {
    const t = await r.text();
    throw new Error(t || r.statusText);
  }
  return r.json();
}

function setActive(view){
  qsa('.nav-btn').forEach(b => b.classList.toggle('active', b.dataset.view === view));
  qsa('.view').forEach(v => v.classList.toggle('hidden', v.id !== `view-${view}`));
}

qsa('.nav-btn').forEach(b => b.addEventListener('click', () => {
  setActive(b.dataset.view);
  if (b.dataset.view === 'instructors') loadInstructors();
  if (b.dataset.view === 'students') loadStudents();
  if (b.dataset.view === 'classes') loadClasses();
}));

// Instructors
async function loadInstructors(){
  const list = qs('#instructor-list');
  list.innerHTML = '<li>Loading...</li>';
  try {
    const items = await fetchJson('/instructors');
    list.innerHTML = items.length ? items.map(i => `<li>${escapeHtml(i.name || '')}</li>`).join('') : '<li>No instructors</li>';
    const select = qs('#class-inst');
    select.innerHTML = items.map(i => `<option value="${i.instId}">${escapeHtml(i.name)}</option>`).join('');
  } catch (e) {
    list.innerHTML = `<li class="error">${escapeHtml(e.message)}</li>`;
  }
}
qs('#instructor-form').addEventListener('submit', async e => {
  e.preventDefault();
  const name = qs('#instructor-name').value.trim();
  if (!name) return;
  try {
    await fetchJson('/instructors', { method:'POST', headers:{'Content-Type':'application/json'}, body: JSON.stringify({ name }) });
    qs('#instructor-name').value='';
    loadInstructors();
  } catch (err) { alert(err.message) }
});

// Students
async function loadStudents(){
  const list = qs('#student-list');
  list.innerHTML = '<li>Loading...</li>';
  try {
    const items = await fetchJson('/students');
    list.innerHTML = items.length ? items.map(s => `<li><div>${escapeHtml(s.name || '')}</div><div class="muted">${escapeHtml(s.major || '')} • ${escapeHtml(s.gradeLvl || '')} • Age ${s.age ?? ''}</div></li>`).join('') : '<li>No students</li>';
  } catch (e) {
    list.innerHTML = `<li class="error">${escapeHtml(e.message)}</li>`;
  }
}
qs('#student-form').addEventListener('submit', async e => {
  e.preventDefault();
  const name = qs('#student-name').value.trim();
  const major = qs('#student-major').value.trim();
  const grade = qs('#student-grade').value.trim();
  const age = parseInt(qs('#student-age').value || '0', 10) || 0;
  if (!name) return;
  try {
    await fetchJson('/students', { method:'POST', headers:{'Content-Type':'application/json'}, body: JSON.stringify({ name, major, gradeLvl: grade, age }) });
    qs('#student-name').value = qs('#student-major').value = qs('#student-grade').value = qs('#student-age').value = '';
    loadStudents();
  } catch (err) { alert(err.message) }
});

// Classes
async function loadClasses(){
  const list = qs('#class-list');
  list.innerHTML = '<li>Loading...</li>';
  try {
    const items = await fetchJson('/classes');
    list.innerHTML = items.length ? items.map(c => `<li><div><strong>${escapeHtml(c.instructorName ?? 'No Instructor')}</strong> — ${escapeHtml(c.mtgTime ?? '')}</div><div class="muted">${escapeHtml(c.room ?? '')}</div></li>`).join('') : '<li>No classes</li>';
  } catch (e) {
    list.innerHTML = `<li class="error">${escapeHtml(e.message)}</li>`;
  }
}
qs('#class-form').addEventListener('submit', async e => {
  e.preventDefault();
  const time = qs('#class-time').value.trim();
  const room = qs('#class-room').value.trim();
  const instId = parseInt(qs('#class-inst').value || '0', 10);
  if (!instId) { alert('Select an instructor'); return; }
  try {
    await fetchJson('/classes', { method:'POST', headers:{'Content-Type':'application/json'}, body: JSON.stringify({ mtgTime: time, room, instId }) });
    qs('#class-time').value = qs('#class-room').value = '';
    loadClasses();
  } catch (err) { alert(err.message) }
});

// helpers
function escapeHtml(s){ return String(s).replace(/[&<>"']/g, c=>({ '&':'&amp;','<':'&lt;','>':'&gt;','"':'&quot;',"'":'&#39;' }[c])); }

// initial
setActive('instructors');
loadInstructors();
loadStudents();
loadClasses();

// from the project folder
dotnet restore
dotnet publish -c Release -o ./publish
sudo systemctl daemon-reload
sudo systemctl enable studenttracker
sudo systemctl start studenttracker
sudo journalctl -u studenttracker -f