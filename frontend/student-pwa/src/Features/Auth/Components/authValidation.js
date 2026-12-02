export const UNIVERSITY_EMAIL_PLACEHOLDER = '123456789@student.ksu.edu.sa';
export const INVALID_EMAIL_MESSAGE = 'أدخل بريدًا إلكترونيًا صحيحًا';

const universityEmailMessage = 'استخدم بريدك الجامعي';
const signupEmailPattern = /^[^\s@]+@[a-z0-9-]+(?:\.[a-z0-9-]+)+$/i;
const universities = {
  'ksu.edu.sa': 'جامعة الملك سعود',
  'kku.edu.sa': 'جامعة الملك خالد',
};

// Login keeps its existing .edu.sa check while signup requires the KSU student domain.
export function universityEmailError(email) {
  const value = email.trim().toLowerCase();
  if (!value) return 'الرجاء إدخال البريد الجامعي';
  if (!/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(value)) return INVALID_EMAIL_MESSAGE;
  return value.endsWith('.edu.sa') ? '' : universityEmailMessage;
}

export function signupEmailError(email) {
  const value = email.trim();
  if (!value) return 'يرجى إدخال البريد الإلكتروني الجامعي';
  if (!signupEmailPattern.test(value)) return INVALID_EMAIL_MESSAGE;
  return value.toLowerCase().endsWith('@student.ksu.edu.sa') ? '' : universityEmailMessage;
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
