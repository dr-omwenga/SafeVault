const ui = {
  form: document.getElementById('registerForm'),
  status: document.getElementById('status'),
  submitBtn: document.getElementById('submitBtn'),
  apiBase: document.getElementById('apiBase'),
  username: document.getElementById('username'),
  email: document.getElementById('email'),
  password: document.getElementById('password'),
  role: document.getElementById('role')
};

function setStatus(type, message) {
  ui.status.className = type ? `status ${type}` : 'status';
  ui.status.textContent = message;
  ui.status.style.display = type ? 'block' : 'none';
}

function setLoading(isLoading) {
  ui.submitBtn.disabled = isLoading;
  ui.submitBtn.textContent = isLoading ? 'Registering...' : 'Register User';
  if (isLoading) {
    ui.status.className = 'status info';
    ui.status.textContent = 'Submitting registration request...';
    ui.status.style.display = 'block';
  }
}

function buildPayload() {
  return {
    username: ui.username.value.trim(),
    email: ui.email.value.trim(),
    password: ui.password.value,
    role: ui.role.value
  };
}

ui.form.addEventListener('submit', async (event) => {
  event.preventDefault();

  if (!ui.form.checkValidity()) {
    setStatus('error', 'Please complete all required fields with valid values.');
    ui.form.reportValidity();
    return;
  }

  const apiBase = ui.apiBase.value.trim().replace(/\/$/, '');
  const payload = buildPayload();

  setLoading(true);

  try {
    const response = await fetch(`${apiBase}/auth/register`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(payload)
    });

    const data = await response.json().catch(() => null);

    if (!response.ok) {
      setStatus('error', data?.message || 'Request failed.');
      return;
    }

    const username = data?.user?.username || payload.username;
    const role = data?.user?.role || payload.role;
    setStatus('success', `Registered ${username} with role ${role}.`);
    ui.password.value = '';
  } catch {
    setStatus('error', 'Network error. Ensure API is running and CORS is enabled.');
  } finally {
    setLoading(false);
  }
});
