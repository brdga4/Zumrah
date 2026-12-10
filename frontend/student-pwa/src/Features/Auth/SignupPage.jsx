import { useEffect, useState } from 'react';
import { useNavigate } from 'react-router-dom';
import Button from '../../Components/Button';
import InputField from '../../Components/InputField';
import SelectField from '../../Components/SelectField';
import { API_BASE_URL } from '../../config';
import {
  INVALID_EMAIL_MESSAGE,
  signupEmailError,
} from './Components/authValidation';
import './authForm.css';
import './SignupPage.css';

// Validate each signup field.
function getFieldError(field, values) {
  const value = values[field];

  switch (field) {
    case 'fullName':
      if (!value.trim()) return 'يرجى إدخال الاسم';
      if (value.trim().length < 2) {
        return 'يرجى إدخال اسم لا يقل عن حرفين';
      }
      return '';

    case 'universityEmail':
      return signupEmailError(value);

    case 'password':
      if (!value) return 'يرجى إدخال كلمة المرور';
      if (
        value.length < 8 ||
        !/[a-zA-Z\u0621-\u064A]/.test(value) ||
        !/[0-9]/.test(value)
      ) {
        return 'كلمة المرور يجب أن تكون 8 أحرف على الأقل وتحتوي على حرف ورقم';
      }
      return '';

    case 'confirmPassword':
      if (!value) return 'يرجى تأكيد كلمة المرور';
      if (value !== values.password) {
        return 'كلمتا المرور غير متطابقتين';
      }
      return '';

    case 'university':
      return value ? '' : 'يرجى اختيار الجامعة';

    case 'college':
      return value ? '' : 'يرجى اختيار الكلية';

    case 'major':
      return value ? '' : 'يرجى اختيار التخصص';

    default:
      return '';
  }
}

export default function SignupPage() {
  const navigate = useNavigate();

  const [values, setValues] = useState({
    university: '',
    college: '',
    major: '',
    fullName: '',
    universityEmail: '',
    password: '',
    confirmPassword: '',
  });
  const [catalog, setCatalog] = useState(null);
  const [collegeResult, setCollegeResult] = useState(null);
  const [errors, setErrors] = useState({});
  const [message, setMessage] = useState('');
  const [submitting, setSubmitting] = useState(false);

  useEffect(() => {
    const controller = new AbortController();
    fetch(`${API_BASE_URL}/api/universities`, { signal: controller.signal })
      .then((response) => {
        if (!response.ok) throw new Error('University catalog unavailable');
        return response.json();
      })
      .then((items) => setCatalog({ items }))
      .catch(() => {
        if (!controller.signal.aborted) setCatalog({ items: [], error: 'تعذر تحميل الجامعات' });
      });
    return () => controller.abort();
  }, []);

  const selectedId = values.university;
  useEffect(() => {
    if (!selectedId) return undefined;
    const controller = new AbortController();
    fetch(`${API_BASE_URL}/api/universities/${selectedId}/colleges`, { signal: controller.signal })
      .then((response) => {
        if (!response.ok) throw new Error('University colleges unavailable');
        return response.json();
      })
      .then(({ colleges }) => {
        const items = colleges.filter((college) => college.majors?.length);
        setCollegeResult({ selectedId, items });
      })
      .catch(() => {
        if (!controller.signal.aborted) {
          setCollegeResult({ selectedId, items: [], error: 'تعذر تحميل كليات الجامعة' });
        }
      });
    return () => controller.abort();
  }, [selectedId]);

  const university = catalog?.items.find((item) => item.universityId === selectedId);
  const currentColleges = collegeResult?.selectedId === selectedId ? collegeResult : null;
  const collegeData = currentColleges?.items || [];
  const majors = collegeData.find((college) => college.collegeId === values.college)?.majors || [];

  function handleChange(event) {
    const { name, value } = event.target;
    const reset = name === 'university' ? { college: '', major: '' }
      : name === 'college' ? { major: '' } : {};
    setValues((previous) => ({ ...previous, ...reset, [name]: value }));
    setErrors((previous) => ({ ...previous, ...reset, [name]: '' }));
    setMessage('');
  }

  // Validate a field when the user leaves it.
  function handleBlur(event) {
    const field = event.target.name;
    const error = getFieldError(field, values);

    setErrors((previous) => ({
      ...previous,
      [field]: error,
    }));
  }

  async function handleSubmit(event) {
    event.preventDefault();
    const form = event.currentTarget;
    setMessage('');

    const fields = Object.keys(values);
    const nextErrors = {};

    fields.forEach((field) => {
      nextErrors[field] = getFieldError(field, values);
    });

    setErrors(nextErrors);

    const firstInvalid = fields.find((field) => nextErrors[field]);

    if (firstInvalid) {
      form.elements.namedItem(firstInvalid)?.focus();
      return;
    }

    const universityEmail = values.universityEmail.trim();
    setSubmitting(true);
    try {
      const response = await fetch(`${API_BASE_URL}/api/auth/student/register`, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({
          name: values.fullName.trim(),
          universityEmail,
          password: values.password,
          universityId: selectedId,
          collegeId: values.college,
          majorId: values.major,
        }),
      });

      if (!response.ok) {
        const error = await response.json().catch(() => null);
        if (error?.code === 'INVALID_EMAIL') {
          // The response applies to the submitted address, which may have been edited.
          if (form.elements.namedItem('universityEmail').value.trim() === universityEmail) {
            setErrors((previous) => ({ ...previous, universityEmail: university ? 'استخدم بريدًا تابعًا للجامعة المختارة' : INVALID_EMAIL_MESSAGE }));
          }
        } else if (error?.code === 'INVALID_UNIVERSITY') {
          setMessage('الجامعة المختارة غير متاحة للتسجيل حاليًا');
        } else if (error?.code === 'OTP_COOLDOWN') {
          setMessage('انتظر دقيقة قبل طلب رمز جديد');
        } else {
          setMessage('تعذر إنشاء الحساب، تأكد من البيانات وحاول مجددًا');
        }
        return;
      }

      // The OTP page uses this address to complete verification.
      sessionStorage.setItem('pendingSignupEmail', universityEmail);
      navigate('/verify-email');
    } catch (error) {
      console.error('Registration failed:', error);
      setMessage('تعذر الاتصال بالخادم، حاول مجددًا');
    } finally {
      setSubmitting(false);
    }
  }

  return (
    <main className="zumrah-signup" dir="rtl">
      {/* Purple welcome section */}
      <section className="auth-welcome" aria-label="مرحبًا بك في زمرة">
        <div className="auth-welcome-brand" aria-label="زُمْرَة">
          زُمْرَة
        </div>

        <div className="auth-welcome-tagline">
          زمرة مجتمع جامعي يصنعه الطلاب للطلاب
        </div>
      </section>

      {/* Signup form */}
      <section
        className="signup-panel"
        aria-label="إنشاء حساب"
      >
        <div className="signup-card">
          <h1>إنشاء حساب في زمرة</h1>

          <p className="subtitle">
            أدخل بياناتك الجامعية لإنشاء حسابك
            والانضمام إلى مجتمع زمرة
          </p>

          <form onSubmit={handleSubmit} noValidate>
            <SelectField
              id="university"
              name="university"
              label="الجامعة"
              wrapValue
              placeholder={catalog ? 'اختر الجامعة' : 'جارٍ تحميل الجامعات'}
              options={(catalog?.items || []).map((item) => ({
                value: item.universityId,
                label: item.universityName,
              }))}
              value={selectedId}
              onChange={handleChange}
              onBlur={handleBlur}
              disabled={!catalog?.items.length}
              error={catalog?.error || (catalog && !catalog.items.length ? 'لا توجد جامعات متاحة' : errors.university)}
            />

            {university?.logoUrl && (
              <img className="signup-university-logo" src={university.logoUrl} alt=""
                referrerPolicy="no-referrer" />
            )}

            <div className="signup-fields-two">
              <SelectField
                id="college"
                name="college"
                label="الكلية"
                wrapValue
                placeholder={!selectedId ? 'اختر الجامعة أولًا' : !currentColleges ? 'جارٍ تحميل الكليات' : 'اختر الكلية'}
                placeholderDisabled={false}
                options={collegeData.map((college) => ({
                  value: college.collegeId,
                  label: college.collegeName,
                }))}
                value={values.college}
                onChange={handleChange}
                onBlur={handleBlur}
                disabled={!collegeData.length}
                error={currentColleges?.error ||
                  (currentColleges && !collegeData.length ? 'لا توجد تخصصات متاحة للتسجيل' : errors.college)}
              />

              <SelectField
                id="major"
                name="major"
                label="التخصص"
                wrapValue
                placeholder={values.college ? 'اختر التخصص' : 'اختر الكلية أولًا'}
                placeholderDisabled={false}
                options={majors.map((major) => ({
                  value: major.majorId,
                  label: major.majorName,
                }))}
                value={values.major}
                onChange={handleChange}
                onBlur={handleBlur}
                disabled={!values.college}
                error={errors.major}
              />
            </div>

            <InputField
              id="fullName"
              name="fullName"
              label="الاسم"
              autoComplete="name"
              placeholder="الاسم الكامل"
              value={values.fullName}
              onChange={handleChange}
              onBlur={handleBlur}
              error={errors.fullName}
            />

            <InputField
              id="universityEmail"
              name="universityEmail"
              label="البريد الجامعي"
              type="email"
              inputMode="email"
              autoComplete="email"
              dir="ltr"
              placeholder={university?.emailDomains?.[0] ? `name@${university.emailDomains[0]}` : 'name@university.edu.sa'}
              value={values.universityEmail}
              onChange={handleChange}
              onBlur={handleBlur}
              error={errors.universityEmail}
            />

            <div className="signup-fields-two">
              <InputField
                id="password"
                name="password"
                label="كلمة المرور"
                type="password"
                autoComplete="new-password"
                placeholder="أدخل كلمة المرور"
                value={values.password}
                onChange={handleChange}
                onBlur={handleBlur}
                error={errors.password}
              />

              <InputField
                id="confirmPassword"
                name="confirmPassword"
                label="تأكيد كلمة المرور"
                type="password"
                autoComplete="new-password"
                placeholder="أعد إدخال كلمة المرور"
                value={values.confirmPassword}
                onChange={handleChange}
                onBlur={handleBlur}
                error={errors.confirmPassword}
              />
            </div>

            {/* Reuse the shared Zumrah button */}
            <div className="signup-action">
              <Button type="submit" fullWidth disabled={submitting || !university}>{submitting ? 'جارٍ الإرسال' : 'إنشاء الحساب'}</Button>
            </div>

            <div className="zumrah-field-error auth-form-error" role="alert">
              {message}
            </div>
          </form>

          <p className="account-switch">
            <span>لديك حساب بالفعل؟</span>
            <a href="/login">تسجيل الدخول</a>
          </p>
        </div>

      </section>
    </main>
  );
}
