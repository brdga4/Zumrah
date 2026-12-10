export const INVALID_EMAIL_MESSAGE = 'أدخل بريدًا إلكترونيًا صحيحًا';

const signupEmailPattern = /^[^\s@]+@[a-z0-9-]+(?:\.[a-z0-9-]+)+$/i;
export function universityEmailError(email) {
  const value = email.trim().toLowerCase();
  if (!value) return 'الرجاء إدخال البريد الجامعي';
  if (!/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(value)) return INVALID_EMAIL_MESSAGE;
  return '';
}

export function signupEmailError(email) {
  const value = email.trim();
  if (!value) return 'يرجى إدخال البريد الإلكتروني الجامعي';
  if (!signupEmailPattern.test(value)) return INVALID_EMAIL_MESSAGE;
  // The server checks the domain against the selected university and its environment.
  return '';
}

export function loginPasswordError(password) {
  return password ? '' : 'الرجاء إدخال كلمة المرور';
}
