export const UNIVERSITY_EMAIL_PLACEHOLDER = '123456789@student.ksu.edu.sa';
export const INVALID_EMAIL_MESSAGE = 'أدخل بريدًا إلكترونيًا صحيحًا';

// Commented out for the MVP showcase because personal emails are allowed.
// const universityEmailMessage = 'استخدم بريدك الجامعي';
const signupEmailPattern = /^[^\s@]+@[a-z0-9-]+(?:\.[a-z0-9-]+)+$/i;
const universities = {
  'ksu.edu.sa': 'جامعة الملك سعود',
  'kku.edu.sa': 'جامعة الملك خالد',
};

export function universityEmailError(email) {
  const value = email.trim().toLowerCase();
  if (!value) return 'الرجاء إدخال البريد الجامعي';
  if (!/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(value)) return INVALID_EMAIL_MESSAGE;
  // Commented out for the MVP showcase to allow personal email at login.
  // return value.endsWith('.edu.sa') ? '' : universityEmailMessage;
  return '';
}

export function signupEmailError(email) {
  const value = email.trim();
  if (!value) return 'يرجى إدخال البريد الإلكتروني الجامعي';
  if (!signupEmailPattern.test(value)) return INVALID_EMAIL_MESSAGE;
  // Commented out for the MVP showcase to allow personal email at signup.
  // return value.toLowerCase().endsWith('@student.ksu.edu.sa') ? '' : universityEmailMessage;
  return '';
}

// Recognition drives the university display and stays separate from signup eligibility.
export function universityForEmail(email) {
  const value = email.trim().toLowerCase();
  if (!signupEmailPattern.test(value)) return '';

  const domain = value.split('@')[1];
  const knownDomain = Object.keys(universities).find(
    (item) => domain === item || domain.endsWith(`.${item}`)
  );
  return knownDomain ? universities[knownDomain] : '';
}

export function loginPasswordError(password) {
  return password ? '' : 'الرجاء إدخال كلمة المرور';
}
