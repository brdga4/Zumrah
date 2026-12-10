import { useEffect, useRef, useState } from 'react';
import { ArrowLeft, ArrowRight, BookOpen, Building2, FileCheck2, Flag, GraduationCap, Pencil, Plus, UserPlus, Users } from 'lucide-react';
import Badge from '@student/Components/Badge';
import Button from '@student/Components/Button';
import Card from '@student/Components/Card';
import ConfirmDialog from '@student/Components/ConfirmDialog';
import Dialog from '@student/Components/Dialog';
import Heading from '@student/Components/Heading';
import InputField from '@student/Components/InputField';
import LoadingIndicator from '@student/Components/LoadingIndicator';
import SelectField from '@student/Components/SelectField';
import Text from '@student/Components/Text';
import { useToast } from '@student/Components/ToastContext';
import AdminPageHeader from '../../Components/AdminPageHeader';
import {
  assignUniversityAdmin, createUniversityAdmin, getAdminUniversities, getUniversityAdmins,
  getUniversityStats, saveUniversity,
} from './universityApi';
import './UniversityManagementPage.css';

const count = new Intl.NumberFormat('ar-SA-u-nu-arab');
const stats = [
  ['students', 'الطلاب', Users],
  ['colleges', 'الكليات', Building2],
  ['majors', 'التخصصات', GraduationCap],
  ['courses', 'المقررات', BookOpen],
  ['pendingFiles', 'ملفات قيد المراجعة', FileCheck2],
  ['pendingReports', 'بلاغات قيد المراجعة', Flag],
];

function matchesSearch(values, query) {
  const normalized = query.trim().toLowerCase();
  return values.some((value) => value?.toLowerCase().includes(normalized));
}

function UniversityStatus({ university }) {
  return <Badge variant={university.isActive ? 'success' : 'soft'}>{university.isActive ? 'مفعّلة' : 'غير مفعّلة'}</Badge>;
}

function UniversityIcon({ university }) {
  return (
    <span className="university-icon">
      {university.logoUrl
        ? <img src={university.logoUrl} alt="" loading="lazy" referrerPolicy="no-referrer" />
        : <Building2 size={24} strokeWidth={1.75} aria-hidden="true" />}
    </span>
  );
}

function FormDialog({ open, onClose, title, formId, onSubmit, children, error, loading, disabled, submitLabel, initialFocusRef }) {
  return (
    <Dialog open={open} title={title} busy={loading} onClose={onClose} initialFocusRef={initialFocusRef} footer={
      <>
        <Button variant="secondary" size="md" disabled={loading} onClick={onClose}>إلغاء</Button>
        <Button type="submit" form={formId} size="md" loading={loading} disabled={disabled}>
          {loading ? 'جارٍ الحفظ' : submitLabel}
        </Button>
      </>
    }>
      <form id={formId} onSubmit={onSubmit}>
        <fieldset className="university-form" disabled={loading}>
          {children}
        </fieldset>
        {error && <p className="zumrah-dialog-error" role="alert">{error}</p>}
      </form>
    </Dialog>
  );
}

function UniversityEditor({ university, ...dialogProps }) {
  const nameRef = useRef(null);
  return (
    <FormDialog {...dialogProps} formId="university-editor" initialFocusRef={nameRef}
      title={university ? 'تعديل الجامعة' : 'إضافة جامعة'}
      submitLabel={university ? 'حفظ التغييرات' : 'إضافة الجامعة'}>
      <div className="university-form-grid">
        <InputField ref={nameRef} id="universityName" name="universityName" label="اسم الجامعة بالعربية"
          defaultValue={university?.universityName} maxLength={200} required />
        <InputField id="universityNameEn" name="universityNameEn" label="اسم الجامعة بالإنجليزية"
          defaultValue={university?.universityNameEn} dir="ltr" maxLength={200} required />
        <InputField id="universityCode" name="universityCode" label="رمز الجامعة"
          defaultValue={university?.universityCode} dir="ltr" maxLength={30} required />
        <InputField id="logoUrl" name="logoUrl" type="url" label="رابط الشعار (HTTPS)"
          defaultValue={university?.logoUrl || ''} dir="ltr" maxLength={500} />
      </div>
      <InputField id="emailDomains" name="emailDomains" label="نطاقات بريد الطلاب"
        defaultValue={university?.emailDomains.join(', ') ?? ''}
        aria-describedby="university-domains-help" dir="ltr" maxLength={4000} />
      <Text id="university-domains-help" size="small" tone="muted">افصل بين النطاقات بفاصلة.</Text>
      <label className="university-checkbox">
        <input type="checkbox" id="universityActive" name="isActive" defaultChecked={university?.isActive ?? false} />
        <span>الجامعة مفعّلة للتسجيل</span>
      </label>
    </FormDialog>
  );
}

function CreateAdminDialog(props) {
  const usernameRef = useRef(null);
  return (
    <FormDialog {...props} formId="university-admin-editor" initialFocusRef={usernameRef}
      title="إضافة مسؤول" submitLabel="إنشاء مسؤول">
      <InputField ref={usernameRef} id="new-admin-name" name="username" label="اسم المستخدم" required minLength={2} maxLength={100} />
      <InputField id="new-admin-email" name="email" type="email" label="البريد الإلكتروني" dir="ltr" required />
      <InputField id="new-admin-password" name="password" type="password" label="كلمة مرور المسؤول"
        autoComplete="new-password" minLength={12} maxLength={100} required />
    </FormDialog>
  );
}

function TransferAdminDialog({ universities, targetId, onChoose, ...dialogProps }) {
  const [sourceId, setSourceId] = useState('');
  const [result, setResult] = useState(null);
  const [query, setQuery] = useState('');
  const [adminId, setAdminId] = useState('');
  const source = universities.find((university) => university.universityId === sourceId);
  const candidates = result?.sourceId === sourceId ? result : null;
  const filtered = (candidates?.admins || []).filter((admin) => matchesSearch([admin.username, admin.email], query));
  const admin = filtered.find((item) => item.adminId === adminId);

  useEffect(() => {
    if (!sourceId) return undefined;
    let current = true;
    getUniversityAdmins(sourceId)
      .then((admins) => { if (current) setResult({ sourceId, admins }); })
      .catch(() => { if (current) setResult({ sourceId, error: 'تعذر تحميل مسؤولي الجامعة' }); });
    return () => { current = false; };
  }, [sourceId]);

  return (
    <FormDialog {...dialogProps} formId="university-admin-transfer" disabled={!admin}
      title="نقل مسؤول" submitLabel="مراجعة النقل" onSubmit={(event) => {
        event.preventDefault();
        if (admin) onChoose(admin, source);
      }}>
      <SelectField id="transfer-source" label="الجامعة الحالية للمسؤول" wrapValue
        value={sourceId} onChange={(event) => {
          setSourceId(event.target.value);
          setResult(null);
          setQuery('');
          setAdminId('');
        }}
        options={universities.filter((item) => item.universityId !== targetId).map((item) => ({
          value: item.universityId, label: item.universityName,
        }))} />
      {sourceId && !candidates && <LoadingIndicator label="جارٍ تحميل المسؤولين" />}
      {candidates?.error && <p className="zumrah-dialog-error" role="alert">{candidates.error}</p>}
      {candidates?.admins?.length === 0 && <Text tone="muted">لا يوجد مسؤولون في هذه الجامعة.</Text>}
      {candidates?.admins?.length > 0 && (
        <>
          <InputField id="transfer-search" type="search" label="البحث عن مسؤول"
            placeholder="الاسم أو البريد الإلكتروني" value={query} onChange={(event) => {
              setQuery(event.target.value);
              setAdminId('');
            }} />
          <SelectField id="transfer-admin" label="المسؤول" wrapValue value={adminId}
            onChange={(event) => setAdminId(event.target.value)} disabled={!filtered.length}
            placeholder={filtered.length ? 'اختر مسؤولًا' : 'لا توجد نتائج'}
            options={filtered.map((item) => ({ value: item.adminId, label: `${item.username} — ${item.email}` }))} />
        </>
      )}
    </FormDialog>
  );
}

export default function UniversityManagementPage({ onUniversitiesChanged }) {
  const { notify } = useToast();
  const [catalog, setCatalog] = useState(null);
  const [selection, setSelection] = useState('');
  const [query, setQuery] = useState('');
  const [details, setDetails] = useState(null);
  const [dialog, setDialog] = useState(null);
  const [confirmation, setConfirmation] = useState(null);
  const [formError, setFormError] = useState('');
  const [saving, setSaving] = useState(false);
  const [revision, setRevision] = useState(0);
  const detailStart = useRef(null);
  const listStart = useRef(null);

  useEffect(() => {
    let current = true;
    getAdminUniversities()
      .then((items) => { if (current) setCatalog({ items }); })
      .catch(() => { if (current) setCatalog({ items: [], error: 'تعذر تحميل الجامعات' }); });
    return () => { current = false; };
  }, [revision]);

  useEffect(() => {
    if (!selection) return undefined;
    let current = true;
    Promise.all([getUniversityStats(selection), getUniversityAdmins(selection)])
      .then(([stats, admins]) => {
        if (current) setDetails({ selection, stats, admins });
      })
      .catch(() => {
        if (current) setDetails({ selection, error: 'تعذر تحميل إحصائيات الجامعة أو مسؤوليها' });
      });
    return () => { current = false; };
  }, [selection, revision]);

  useEffect(() => {
    if (selection) detailStart.current?.focus();
  }, [selection]);

  const selected = catalog?.items.find((item) => item.universityId === selection);
  const selectedDetails = details?.selection === selection ? details : null;
  const displayed = (catalog?.items || []).filter((item) => matchesSearch(
    [item.universityName, item.universityNameEn, item.universityCode], query,
  )).toSorted((first, second) => Number(second.isActive) - Number(first.isActive));

  function openDialog(type, university) {
    setFormError('');
    setDialog({ type, university });
  }

  function closeDialog() {
    setDialog(null);
    setFormError('');
  }

  function cancelConfirmation() {
    setConfirmation(null);
    setFormError('');
  }

  function selectUniversity(id) {
    setDetails(null);
    setSelection(id);
  }

  function showList() {
    selectUniversity('');
    requestAnimationFrame(() => listStart.current?.focus());
  }

  async function runAction(request, success, failure) {
    setSaving(true);
    setFormError('');
    try {
      await request();
      closeDialog();
      setConfirmation(null);
      setRevision((value) => value + 1);
      notify({ type: 'success', message: success });
    } catch (error) {
      setFormError(failure(error));
    } finally {
      setSaving(false);
    }
  }

  function persistUniversity(payload) {
    return runAction(async () => {
      const saved = await saveUniversity(dialog.university?.universityId, payload);
      setCatalog((previous) => ({ items: [...(previous?.items || [])
        .filter((item) => item.universityId !== saved.universityId), saved] }));
      if (!dialog.university) selectUniversity(saved.universityId);
      onUniversitiesChanged();
    }, 'تم حفظ الجامعة', (error) => error.status === 409
      ? 'رمز الجامعة أو أحد نطاقات البريد مستخدم بالفعل'
      : 'تعذر حفظ الجامعة. تحقق من البيانات ونطاقات البريد ورابط الشعار.');
  }

  function submitUniversity(event) {
    event.preventDefault();
    const form = new FormData(event.currentTarget);
    const payload = {
      ...Object.fromEntries(form),
      emailDomains: form.get('emailDomains').split(/[،,\s]+/).filter(Boolean),
      isActive: form.has('isActive'),
    };
    if (dialog.university?.isActive && !payload.isActive) {
      setFormError('');
      setConfirmation({ type: 'deactivate', payload });
    } else {
      void persistUniversity(payload);
    }
  }

  function submitAdmin(event) {
    event.preventDefault();
    const fields = Object.fromEntries(new FormData(event.currentTarget));
    void runAction(() => createUniversityAdmin(selection, fields), 'تم إنشاء مسؤول الجامعة',
      (error) => error.status === 409 ? 'اسم المستخدم أو البريد الإلكتروني مستخدم بالفعل' : 'تعذر إنشاء المسؤول. تحقق من البيانات.');
  }

  return (
    <section className="university-management" dir="rtl">
      <AdminPageHeader title="إدارة الجامعات">
        <Button className="admin-page-header__primary-action" onClick={() => openDialog('university')}>
          <Plus aria-hidden="true" /> إضافة جامعة
        </Button>
      </AdminPageHeader>

      {selected ? (
        <section className="university-details">
          <Button className="university-back" variant="secondary" size="sm" onClick={showList}>
            <ArrowRight size={18} aria-hidden="true" /> جميع الجامعات
          </Button>
          <Card className="university-summary">
            <UniversityIcon university={selected} />
            <div className="university-card__name">
              <Heading level={2} ref={detailStart} tabIndex={-1}>{selected.universityName}</Heading>
              <Text tone="muted" size="small"><bdi>{selected.universityNameEn}</bdi> · <bdi>{selected.universityCode}</bdi></Text>
            </div>
            <UniversityStatus university={selected} />
            <Button variant="secondary" size="sm" onClick={() => openDialog('university', selected)}>
              <Pencil size={18} aria-hidden="true" /> تعديل
            </Button>
          </Card>
          <Heading level={2} className="university-section-title">إحصائيات الجامعة ومسؤولوها</Heading>
          {!selectedDetails && <LoadingIndicator label="جارٍ تحميل بيانات الجامعة" />}
          {selectedDetails?.error && (
            <Card className="university-state">
              <Text role="alert">{selectedDetails.error}</Text>
              <Button variant="secondary" size="sm" onClick={() => {
                setDetails(null);
                setRevision((value) => value + 1);
              }}>حاول مجددًا</Button>
            </Card>
          )}
          {selectedDetails?.stats && (
            <dl className="university-stats">
              {stats.map(([key, label, Icon]) => (
                <Card key={key} className="university-stat">
                  <span className="university-icon"><Icon size={20} strokeWidth={1.75} aria-hidden="true" /></span>
                  <div>
                    <dt>{label}</dt>
                    <dd>{count.format(selectedDetails.stats[key])}</dd>
                  </div>
                </Card>
              ))}
            </dl>
          )}
          <section aria-labelledby="university-admin-heading">
            <header className="university-admin-header">
              <Heading id="university-admin-heading" level={3}>مسؤولو الجامعة</Heading>
              <div className="university-actions">
                <Button variant="secondary" size="sm" onClick={() => openDialog('admin')}>
                  <UserPlus size={18} aria-hidden="true" /> إضافة مسؤول
                </Button>
                <Button variant="secondary" size="sm" disabled={catalog.items.length < 2}
                  onClick={() => openDialog('transfer')}>نقل مسؤول</Button>
              </div>
            </header>
            {selectedDetails?.admins?.length > 0 ? (
              <Card className="university-admin-table-card">
                <table className="university-admin-table" aria-labelledby="university-admin-heading">
                  <thead><tr><th scope="col">اسم المستخدم</th><th scope="col">البريد الإلكتروني</th></tr></thead>
                  <tbody>
                    {selectedDetails.admins.map((admin) => (
                      <tr key={admin.adminId}><td><bdi>{admin.username}</bdi></td><td><bdi>{admin.email}</bdi></td></tr>
                    ))}
                  </tbody>
                </table>
              </Card>
            ) : selectedDetails?.admins && <Card className="university-state"><Text tone="muted">لا يوجد مسؤولون لهذه الجامعة.</Text></Card>}
          </section>
        </section>
      ) : (
        <section aria-label="قائمة الجامعات" tabIndex={-1} ref={listStart}>
          {!catalog ? (
            <Card className="university-state"><LoadingIndicator label="جارٍ تحميل الجامعات" /></Card>
          ) : catalog.error ? (
            <Card className="university-state">
              <Text role="alert">{catalog.error}</Text>
              <Button variant="secondary" size="sm" onClick={() => {
                setCatalog(null);
                setRevision((value) => value + 1);
              }}>حاول مجددًا</Button>
            </Card>
          ) : catalog.items.length ? (
            <>
              <div className="university-toolbar">
                <InputField id="university-search" label="البحث عن جامعة" type="search" placeholder="اسم الجامعة أو رمزها"
                  value={query} onChange={(event) => setQuery(event.target.value)} />
                <Text tone="muted" size="small" role="status">{count.format(displayed.length)} نتيجة</Text>
              </div>
              {displayed.length ? (
                <div className="university-list">
                  {displayed.map((item) => (
                    <Card key={item.universityId} className="university-card" role="article">
                      <div className="university-card__heading">
                        <UniversityIcon university={item} />
                        <div className="university-card__name">
                          <Heading level={2}>{item.universityName}</Heading>
                          <Text tone="muted" size="small"><bdi>{item.universityNameEn}</bdi> · <bdi>{item.universityCode}</bdi></Text>
                        </div>
                        <UniversityStatus university={item} />
                      </div>
                      <div className="university-card__footer">
                        <Button variant="secondary" size="sm" onClick={() => selectUniversity(item.universityId)}>
                          عرض التفاصيل <ArrowLeft size={18} aria-hidden="true" />
                        </Button>
                        <Button variant="secondary" size="sm" onClick={() => openDialog('university', item)}>
                          <Pencil size={18} aria-hidden="true" /> تعديل
                        </Button>
                      </div>
                    </Card>
                  ))}
                </div>
              ) : <Card className="university-state"><Text tone="muted">لا توجد جامعات مطابقة للبحث.</Text></Card>}
            </>
          ) : <Card className="university-state"><Text tone="muted">لا توجد جامعات بعد.</Text></Card>}
        </section>
      )}

      {dialog?.type === 'university' && (
        <UniversityEditor open={!confirmation} university={dialog.university} loading={saving} error={formError}
          onClose={closeDialog} onSubmit={submitUniversity} />
      )}
      {dialog?.type === 'admin' && (
        <CreateAdminDialog open loading={saving} error={formError} onClose={closeDialog} onSubmit={submitAdmin} />
      )}
      {dialog?.type === 'transfer' && (
        <TransferAdminDialog open={!confirmation} loading={saving} error={formError}
          universities={catalog.items} targetId={selection} onClose={closeDialog}
          onChoose={(admin, source) => {
            setFormError('');
            setConfirmation({ type: 'transfer', admin, source });
          }} />
      )}
      {confirmation && (
        <ConfirmDialog open onClose={cancelConfirmation} loading={saving} error={formError}
          destructive={confirmation.type === 'deactivate'}
          title={confirmation.type === 'deactivate' ? 'تعطيل الجامعة' : 'تأكيد نقل المسؤول'}
          confirmLabel={confirmation.type === 'deactivate' ? 'تعطيل الجامعة' : 'نقل المسؤول'}
          message={confirmation.type === 'deactivate'
            ? `سيُوقف التعطيل تسجيل ووصول طلاب ${dialog.university.universityName} إلى زمرة.`
            : <>سينتقل <bdi>{confirmation.admin.username}</bdi> من {confirmation.source.universityName} إلى {selected.universityName}.</>}
          onConfirm={() => {
            if (confirmation.type === 'deactivate') void persistUniversity(confirmation.payload);
            else void runAction(() => assignUniversityAdmin(selection, confirmation.admin.adminId),
              'تم نقل المسؤول', () => 'تعذر نقل المسؤول. حاول مجددًا.');
          }} />
      )}
    </section>
  );
}
